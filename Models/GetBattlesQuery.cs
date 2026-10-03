namespace Models;

public class GetBattlesQuery(Guid? tournamentId = null, string? status = null, int? round = null,
    Guid? playerId = null)
{
    public Guid? TournamentId { get; } = tournamentId;

    public string? Status { get; } = status;

    public int? Round { get; } = round;

    public Guid? PlayerId { get; } = playerId;
}
