namespace Models;

public class CreateTournamentRequest(
    string code,
    string name,
    string description,
    DateTime startDate,
    DateTime endDate,
    int capacity,
    Guid organizerId,
    Guid? eloRuleId = null)
{
    public string Code { get; } = code;

    public string Name { get; } = name;

    public string Description { get; } = description;

    public DateTime StartDate { get; } = startDate;

    public DateTime EndDate { get; } = endDate;

    public int Capacity { get; } = capacity;

    public Guid OrganizerId { get; } = organizerId;

    public Guid? EloRuleId { get; } = eloRuleId;
}
