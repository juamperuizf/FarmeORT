using Domain.Enums;

namespace IDataAccess;

public class EnrollmentFilter(Guid? playerId = null, Guid? organizerId = null, Guid? tournamentId = null,
    EnrollmentStatus? status = null, DateTime? dateFrom = null, DateTime? dateTo = null)
{
    public Guid? PlayerId { get; } = playerId;

    public Guid? OrganizerId { get; } = organizerId;

    public Guid? TournamentId { get; } = tournamentId;

    public EnrollmentStatus? Status { get; } = status;

    public DateTime? DateFrom { get; } = dateFrom;

    public DateTime? DateTo { get; } = dateTo;
}
