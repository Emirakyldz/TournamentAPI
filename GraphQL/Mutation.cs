
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using HotChocolate.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TournamentAPI.Data;
using TournamentAPI.Models;

namespace TournamentAPI.GraphQL;

public class Mutation
{
    public class LoginPayload
    {
        public string Token { get; set; } = string.Empty;
        public User? User { get; set; }
    }

    public async Task<LoginPayload> Login(
        string email, 
        string password, 
        AppDbContext context, 
        [Service] IConfiguration configuration)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null || user.PasswordHash != password) // In real app, use hashing!
        {
            throw new GraphQLException("Invalid credentials");
        }

        var token = GenerateJwtToken(user, configuration);
        return new LoginPayload { Token = token, User = user };
    }

    public async Task<User> Register(
        string firstName, 
        string lastName, 
        string email, 
        string password, 
        AppDbContext context)
    {
        if (await context.Users.AnyAsync(u => u.Email == email))
        {
            throw new GraphQLException("User already exists");
        }

        var user = new User
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            PasswordHash = password // In real app, hash this!
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();

        return user;
    }

    [Authorize]
    public async Task<Tournament> CreateTournament(
        string name, 
        DateTime startDate, 
        AppDbContext context)
    {
        var tournament = new Tournament
        {
            Name = name,
            StartDate = startDate,
            Status = "Pending"
        };

        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        return tournament;
    }

    [Authorize]
    public async Task<Tournament> JoinTournament(
        int tournamentId, 
        AppDbContext context,
        ClaimsPrincipal claimsPrincipal)
    {
        var userIdString = claimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        int userId = int.Parse(userIdString!);

        var tournament = await context.Tournaments.Include(t => t.Participants).FirstOrDefaultAsync(t => t.Id == tournamentId);
        if (tournament == null) throw new GraphQLException("Tournament not found");
        
        var user = await context.Users.FindAsync(userId);
        if (user == null) throw new GraphQLException("User not found");

        if (tournament.Participants.Any(p => p.Id == userId))
        {
            throw new GraphQLException("Already joined");
        }

        tournament.AddParticipant(user);
        await context.SaveChangesAsync();

        return tournament;
    }

    [Authorize]
    public async Task<Tournament> StartTournament(
        int tournamentId, 
        AppDbContext context)
    {
        var tournament = await context.Tournaments
            .Include(t => t.Participants)
            .Include(t => t.Bracket)
            .FirstOrDefaultAsync(t => t.Id == tournamentId);

        if (tournament == null) throw new GraphQLException("Tournament not found");
        if (tournament.Status != "Pending") throw new GraphQLException("Tournament already started or finished");
        if (tournament.Participants.Count < 2) throw new GraphQLException("Not enough participants");

        tournament.Start();
        
        // Generate bracket logic here directly for simplicity
        var bracket = new Bracket { Tournament = tournament };
        bracket.GenerateBracket(tournament.Participants.ToList());
        
        context.Brackets.Add(bracket);
        await context.SaveChangesAsync();

        return tournament;
    }

    [Authorize]
    public async Task<Match> PlayMatch(
        int matchId, 
        int winnerId, 
        AppDbContext context,
        ClaimsPrincipal claimsPrincipal)
    {
         // Verify user is part of the match or admin? 
         // For simplicity, allowing any authorized user to update match if they are valid.
         // Or maybe strictly one of the players.
         
        var match = await context.Matches
            .Include(m => m.Player1)
            .Include(m => m.Player2)
            .Include(m => m.Bracket)
            .FirstOrDefaultAsync(m => m.Id == matchId); // Simplified query

        if (match == null) throw new GraphQLException("Match not found");

        var winner = await context.Users.FindAsync(winnerId);
        if (winner == null) throw new GraphQLException("Winner not found");

        if (match.Player1Id != winnerId && match.Player2Id != winnerId)
        {
            throw new GraphQLException("Selected winner is not part of this match");
        }

        match.Play(winner);
        await context.SaveChangesAsync();

        return match;
    }

    [Authorize]
    public async Task<Tournament> FinishTournament(
        int tournamentId,
        AppDbContext context)
    {
        var tournament = await context.Tournaments
            .Include(t => t.Bracket)
            .ThenInclude(b => b.Matches)
            .ThenInclude(m => m.Winner)
            .FirstOrDefaultAsync(t => t.Id == tournamentId);

        if (tournament == null) throw new GraphQLException("Tournament not found");

        // Logic to determine winner:
        // In a real APP, we would traverse the bracket. 
        // For this simplified version (Round 1 only), we'll check if there's a match with a winner.
        // If multiple matches, we can't easily determine without logic.
        // Let's just say: If there is a Bracket matches, and the last match has a winner, that's the winner.
        
        User? winner = null;
        if (tournament.Bracket != null && tournament.Bracket.Matches.Any())
        {
            var lastMatch = tournament.Bracket.Matches.LastOrDefault(); // Simplistic assumption
            if (lastMatch?.Winner != null)
            {
                winner = lastMatch.Winner;
            }
        }

        tournament.Finish();
        if (winner != null)
        {
            tournament.Winner = winner;
        }

        await context.SaveChangesAsync();
        return tournament;
    }

    private string GenerateJwtToken(User user, IConfiguration configuration)
    {
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email)
        };

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.Now.AddDays(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
