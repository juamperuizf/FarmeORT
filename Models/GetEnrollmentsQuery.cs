namespace Models;

public class GetEnrollmentsQuery(Guid? tournamentId = null, string? status = null, DateTime? dateFrom = null,
    DateTime? dateTo = null)
{
    public Guid? TournamentId { get; } = tournamentId;

    public string? Status { get; } = status;

    public DateTime? DateFrom { get; } = dateFrom;

    public DateTime? DateTo { get; } = dateTo;
}
