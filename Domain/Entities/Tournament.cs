using Domain.Enums;

namespace Domain.Entities;

public class Tournament
{
    private Tournament()
    {
    }

    public Tournament(string code, string name, string description,
        DateTime startDate, DateTime endDate, int capacity, User organizer)
    {
        Id = Guid.NewGuid();
        Code = code;
        Name = name;
        Description = description;
        StartDate = startDate;
        EndDate = endDate;
        Capacity = capacity;
        Organizer = organizer;
        Status = TournamentStatus.Open;
    }

    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public int Capacity { get; private set; }
    public User Organizer { get; private set; } = null!;
    public TournamentStatus Status { get; private set; }
}
