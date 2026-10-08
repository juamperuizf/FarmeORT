namespace IDataAccess;

public interface IRankingRepository
{
    IReadOnlyList<PlayerStanding> GetStandings(RankingFilter filter);
}
