using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IRankingService
{
    (IReadOnlyList<RankingEntryResponse>? Ranking, Notification Notification) GetRanking(GetRankingQuery query);
}
