using Domain.Entities;

namespace Domain.Matchmaking;

public interface IMatchmakingStrategy
{
    /// <summary>
    /// Pairs eligible players without modifying the input or choosing who starts a battle.
    /// </summary>
    /// <param name="players">Distinct players, supplied as an even-sized list of at least two by round generation.</param>
    /// <returns>The ordered player pairs.</returns>
    IReadOnlyList<PlayerPair> Pair(IReadOnlyList<User> players);
}
