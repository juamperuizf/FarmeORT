using Domain.Entities;

namespace Domain.Matchmaking;

public class EloDescendingPairing : IMatchmakingStrategy
{
    public IReadOnlyList<PlayerPair> Pair(IReadOnlyList<User> players)
    {
        var orderedPlayers = players.OrderByDescending(player => player.Elo)
            .ThenBy(player => player.Id).ToList();
        var pairs = new List<PlayerPair>();

        for(var index = 0; index < orderedPlayers.Count / 2; index++)
        {
            pairs.Add(new PlayerPair(orderedPlayers[index], orderedPlayers[orderedPlayers.Count - 1 - index]));
        }

        return pairs;
    }
}
