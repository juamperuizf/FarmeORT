using Domain.Entities;

namespace Domain.Elo;

public class StandardEloCalculator : IEloCalculator
{
    private const int MinimumElo = 100;

    public (int WinnerElo, int LoserElo) Calculate(User winner, User loser, int kFactor)
    {
        var winnerElo = CalculateNewElo(winner.Elo, loser.Elo, 1, kFactor);
        var loserElo = CalculateNewElo(loser.Elo, winner.Elo, 0, kFactor);
        return (winnerElo, loserElo);
    }

    private static int CalculateNewElo(int playerElo, int opponentElo, int score, int kFactor)
    {
        var expectedScore = 1 / (1 + Math.Pow(10, (opponentElo - playerElo) / 400.0));
        var roundedElo = (int)Math.Round(playerElo + (kFactor * (score - expectedScore)),
            MidpointRounding.AwayFromZero);
        return Math.Max(MinimumElo, roundedElo);
    }
}
