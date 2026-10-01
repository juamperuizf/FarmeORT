using Domain.Entities;

namespace Domain.Matchmaking;

public class EloDescendingPairing : IMatchmakingStrategy
{
    public IReadOnlyList<PlayerPair> Pair(IReadOnlyList<User> players)
    {
        var orderedPlayers = players.OrderByDescending(player => player.Elo).ToList();

        return [new PlayerPair(orderedPlayers[0], orderedPlayers[^1])];
    }
}
