namespace IDataAccess;

public class RankingFilter(int top, Guid? tournamentId = null)
{
    public int Top { get; } = top;

    public Guid? TournamentId { get; } = tournamentId;
}
