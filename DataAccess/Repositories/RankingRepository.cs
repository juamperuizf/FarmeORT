using IDataAccess;

namespace DataAccess.Repositories;

public class RankingRepository(FarmeOrtDbContext context) : IRankingRepository
{
    public IReadOnlyList<PlayerStanding> GetStandings(RankingFilter filter)
    {
        _ = context;
        throw new NotImplementedException();
    }
}
