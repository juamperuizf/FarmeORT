using Domain.Enums;

namespace IDataAccess;

public class TournamentFilter(
    IReadOnlyList<TournamentStatus> visibleStatuses,
    TournamentStatus? status = null,
    DateTime? dateFrom = null,
    DateTime? dateTo = null,
    string? name = null,
    Guid? requiredSkillId = null)
{
    public IReadOnlyList<TournamentStatus> VisibleStatuses { get; } = visibleStatuses;

    public TournamentStatus? Status { get; } = status;

    public DateTime? DateFrom { get; } = dateFrom;

    public DateTime? DateTo { get; } = dateTo;

    public string? Name { get; } = name;

    public Guid? RequiredSkillId { get; } = requiredSkillId;
}
