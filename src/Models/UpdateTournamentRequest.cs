namespace Models;

public class UpdateTournamentRequest(
    string name,
    string description,
    DateTime startDate,
    DateTime endDate,
    int capacity,
    Guid organizerId,
    Guid? eloRuleId = null)
{
    public string Name { get; } = name;

    public string Description { get; } = description;

    public DateTime StartDate { get; } = startDate;

    public DateTime EndDate { get; } = endDate;

    public int Capacity { get; } = capacity;

    public Guid OrganizerId { get; } = organizerId;

    public Guid? EloRuleId { get; } = eloRuleId;
}
