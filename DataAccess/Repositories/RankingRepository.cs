using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class RankingRepository(FarmeOrtDbContext context) : IRankingRepository
{
    public IReadOnlyList<PlayerStanding> GetStandings(RankingFilter filter)
    {
        return context.Users.AsNoTracking()
            .OrderByDescending(user => user.Elo)
            .ThenBy(user => user.Nickname)
            .Select(user => new PlayerStanding(user.Nickname, user.Elo, 0, 0))
            .ToList();
    }
}
