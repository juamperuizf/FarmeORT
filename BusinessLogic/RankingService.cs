using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class RankingService(IRankingRepository rankingRepository, ITournamentRepository tournamentRepository)
    : IRankingService
{
    private const int DefaultTop = 10;

    public (IReadOnlyList<RankingEntryResponse>? Ranking, Notification Notification) GetRanking(
        GetRankingQuery query)
    {
        var notification = new Notification();
        var top = query.Top ?? DefaultTop;
        if(top < 1)
        {
            notification.AddError("Top must be at least 1.");
            return (null, notification);
        }

        if(query.TournamentId is not null && tournamentRepository.GetById(query.TournamentId.Value) is null)
        {
            notification.AddError("Tournament was not found.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        var standings = rankingRepository.GetStandings(new RankingFilter(top, query.TournamentId));
        var ranking = standings
            .Select((standing, index) => new RankingEntryResponse(index + 1, standing.Nickname, standing.Elo,
                standing.Wins, standing.Losses))
            .ToList();
        return (ranking, notification);
    }
}
