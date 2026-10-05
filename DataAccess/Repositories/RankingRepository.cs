using Domain.Enums;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class RankingRepository(FarmeOrtDbContext context) : IRankingRepository
{
    public IReadOnlyList<PlayerStanding> GetStandings(RankingFilter filter)
    {
        var players = context.Users.AsNoTracking()
            .Where(user => user.IsActive && user.Role == Role.Player);
        var finishedBattles = context.Battles.Where(battle => battle.Status == BattleStatus.Finished);

        if(filter.TournamentId is not null)
        {
            var tournamentId = filter.TournamentId.Value;
            players = players.Where(user => context.Enrollments.Any(enrollment =>
                enrollment.Player.Id == user.Id && enrollment.Tournament.Id == tournamentId
                && (enrollment.Status == EnrollmentStatus.Accepted
                    || enrollment.Status == EnrollmentStatus.Eliminated)));
            finishedBattles = finishedBattles.Where(battle => battle.Round.Tournament.Id == tournamentId);
        }

        return players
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
