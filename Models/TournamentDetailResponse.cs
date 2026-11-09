namespace Models;

public class TournamentDetailResponse(
    Guid id,
    string code,
    string name,
    string description,
    DateTime startDate,
    DateTime endDate,
    int capacity,
    Guid organizerId,
    string status,
    int acceptedEnrollments,
    string organizerName,
    IReadOnlyList<SkillResponse> requiredSkills,
    IReadOnlyList<PlayerSummaryResponse> acceptedPlayers,
    IReadOnlyList<RoundResponse> rounds,
    string? championNickname,
    Guid eloRuleId,
    string? suspensionReason = null)
{
    public Guid Id { get; } = id;

    public string Code { get; } = code;

    public string Name { get; } = name;

    public string Description { get; } = description;

    public DateTime StartDate { get; } = startDate;

    public DateTime EndDate { get; } = endDate;

    public int Capacity { get; } = capacity;

    public Guid OrganizerId { get; } = organizerId;

    public string Status { get; } = status;

    public int AcceptedEnrollments { get; } = acceptedEnrollments;

    public string OrganizerName { get; } = organizerName;

    public IReadOnlyList<SkillResponse> RequiredSkills { get; } = requiredSkills;

    public IReadOnlyList<PlayerSummaryResponse> AcceptedPlayers { get; } = acceptedPlayers;

    public IReadOnlyList<RoundResponse> Rounds { get; } = rounds;

    public string? ChampionNickname { get; } = championNickname;

    public Guid EloRuleId { get; } = eloRuleId;

    public string? SuspensionReason { get; } = suspensionReason;
}
