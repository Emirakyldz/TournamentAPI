
namespace TournamentAPI.Models;

public class Tournament
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public string Status { get; set; } = "Pending"; // Pending, Active, Finished

    public ICollection<User> Participants { get; set; } = new List<User>();
    public Bracket? Bracket { get; set; }

    public int? WinnerId { get; set; }
    public User? Winner { get; set; }

    public void AddParticipant(User user)
    {
        if (Status == "Pending")
        {
            Participants.Add(user);
        }
    }

    public void Start()
    {
        if (Participants.Count >= 2) 
        {
            Status = "Active";
            // Bracket generation logic will be called from service/mutation usually, 
            // but we invoke method here if we had full domain logic. 
            // For now, we just set status. Bracket generation likely happens externally or via Bracket method.
        }
    }

    public void Finish()
    {
        Status = "Finished";
    }
}
