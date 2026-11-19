using Domain.Enums;

namespace IDataAccess;

public class BattleFilter(Guid tournamentId, BattleStatus? status = null, int? round = null, Guid? playerId = null)
{
    public Guid TournamentId { get; } = tournamentId;

    public BattleStatus? Status { get; } = status;

    public int? Round { get; } = round;

    public Guid? PlayerId { get; } = playerId;
}
