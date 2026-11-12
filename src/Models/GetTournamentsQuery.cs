namespace Models;

public class GetTournamentsQuery(string? status = null, DateTime? dateFrom = null, DateTime? dateTo = null,
    string? name = null, Guid? requiredSkillId = null)
{
    public string? Status { get; } = status;

    public DateTime? DateFrom { get; } = dateFrom;

    public DateTime? DateTo { get; } = dateTo;

    public string? Name { get; } = name;

    public Guid? RequiredSkillId { get; } = requiredSkillId;
}
