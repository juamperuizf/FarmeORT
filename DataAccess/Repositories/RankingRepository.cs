using Domain.Enums;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class RankingRepository(FarmeOrtDbContext context) : IRankingRepository
{
    public IReadOnlyList<PlayerStanding> GetStandings(RankingFilter filter)
    {
        var finishedBattles = context.Battles.Where(battle => battle.Status == BattleStatus.Finished);

        return context.Users.AsNoTracking()
            .Where(user => user.IsActive && user.Role == Role.Player)
            .OrderByDescending(user => user.Elo)
            .ThenBy(user => user.Nickname)
            .Take(filter.Top)
            .Select(user => new PlayerStanding(user.Nickname, user.Elo,
                finishedBattles.Count(battle => battle.Winner!.Id == user.Id),
                finishedBattles.Count(battle => battle.Winner!.Id != user.Id
                    && (battle.PlayerA.Id == user.Id || battle.PlayerB.Id == user.Id))))
            .ToList();
    }
}
