
using HotChocolate.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TournamentAPI.Data;
using TournamentAPI.Models;

namespace TournamentAPI.GraphQL;

public class Query
{
    [UseProjection]
    [UseFiltering]
    [UseSorting]
    public IQueryable<Tournament> GetTournaments(AppDbContext context)
    {
        return context.Tournaments.Include(t => t.Participants);
    }

    [Authorize]
    [UseProjection]
    [UseFiltering]
    [UseSorting]
    public IQueryable<Match> GetMyMatches(AppDbContext context, ClaimsPrincipal claimsPrincipal)
    {
        var userIdString = claimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdString, out int userId))
        {
            return Enumerable.Empty<Match>().AsQueryable();
        }

        return context.Matches
            .Where(m => m.Player1Id == userId || m.Player2Id == userId);
    }
}
