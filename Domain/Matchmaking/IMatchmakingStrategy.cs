using Domain.Entities;

namespace Domain.Matchmaking;

public interface IMatchmakingStrategy
{
    IReadOnlyList<PlayerPair> Pair(IReadOnlyList<User> players);
}
