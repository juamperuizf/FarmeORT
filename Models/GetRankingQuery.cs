namespace Models;

public class GetRankingQuery(int? top = null, Guid? tournamentId = null)
{
    public int? Top { get; } = top;

    public Guid? TournamentId { get; } = tournamentId;
}
