using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class RankingService(IRankingRepository rankingRepository, ITournamentRepository tournamentRepository)
    : IRankingService
{
    public (IReadOnlyList<RankingEntryResponse>? Ranking, Notification Notification) GetRanking(
        GetRankingQuery query)
    {
        _ = rankingRepository;
        _ = tournamentRepository;
        throw new NotImplementedException();
    }
}
