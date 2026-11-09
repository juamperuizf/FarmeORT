using Domain.Enums;

namespace BusinessLogic;

internal static class TournamentVisibility
{
    private static readonly IReadOnlyList<TournamentStatus> PublicStatuses =
        [TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Suspended, TournamentStatus.Finished];

    private static readonly IReadOnlyList<TournamentStatus> AllStatuses =
        [TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Suspended, TournamentStatus.Finished,
            TournamentStatus.Cancelled];

    internal static IReadOnlyList<TournamentStatus> For(bool isAuthenticated)
    {
        return isAuthenticated ? AllStatuses : PublicStatuses;
    }
}
