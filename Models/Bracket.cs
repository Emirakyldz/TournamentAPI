
namespace TournamentAPI.Models;

public class Bracket
{
    public int Id { get; set; }
    public int TournamentId { get; set; }
    public Tournament Tournament { get; set; } = null!;
    public ICollection<Match> Matches { get; set; } = new List<Match>();

    public void GenerateBracket(List<User> participants)
    {
        // Simple pairing logic for Round 1
        int matchCount = participants.Count / 2;
        for (int i = 0; i < matchCount; i++)
        {
            var match = new Match
            {
                Round = 1,
                Player1 = participants[i * 2],
                Player2 = participants[i * 2 + 1]
            };
            Matches.Add(match);
        }
    }
}
