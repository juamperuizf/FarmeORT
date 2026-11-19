using Domain.Entities;

namespace Domain.Elo;

public interface IEloCalculator
{
    /// <summary>
    /// Calculates both new Elo values from the players' current ratings without modifying them.
    /// </summary>
    /// <param name="winner">The battle winner with their Elo before resolution.</param>
    /// <param name="loser">The battle loser with their Elo before resolution.</param>
    /// <param name="kFactor">The K factor of the tournament's Elo rule.</param>
    /// <returns>The winner's and loser's new Elo values.</returns>
    (int WinnerElo, int LoserElo) Calculate(User winner, User loser, int kFactor);
}
