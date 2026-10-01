using Domain.Entities;

namespace Domain.Matchmaking;

public class EloDescendingPairing : IMatchmakingStrategy
{
    public IReadOnlyList<PlayerPair> Pair(IReadOnlyList<User> players)
    {
        return [];
    }
}
