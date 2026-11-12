using Domain.Elo;
using Domain.Entities;
using Domain.Enums;

namespace TestDomain;

[TestClass]
public class StandardEloCalculatorTests
{
    [TestMethod]
    public void Should_CalculateBothEloValues_When_EqualPlayersFinishBattle()
    {
        var winner = CreatePlayer("winner");
        var loser = CreatePlayer("loser");
        IEloCalculator calculator = new StandardEloCalculator();

        var (winnerElo, loserElo) = calculator.Calculate(winner, loser, 32);

        Assert.AreEqual(1216, winnerElo);
        Assert.AreEqual(1184, loserElo);
        Assert.AreEqual(1200, winner.Elo);
        Assert.AreEqual(1200, loser.Elo);
    }

    [TestMethod]
    public void Should_KeepLoserAtMinimumElo_When_LosingAt100()
    {
        var winner = CreatePlayer("winner", 100);
        var loser = CreatePlayer("loser", 100);
        IEloCalculator calculator = new StandardEloCalculator();

        var (winnerElo, loserElo) = calculator.Calculate(winner, loser, 32);

        Assert.AreEqual(116, winnerElo);
        Assert.AreEqual(100, loserElo);
        Assert.AreEqual(100, winner.Elo);
        Assert.AreEqual(100, loser.Elo);
    }

    [TestMethod]
    [DataRow(1000, 1400, 1029, 1371)]
    [DataRow(1400, 1000, 1403, 997)]
    public void Should_UseOpponentElo_When_CalculatingWinnerAndLoser(int winnerBefore, int loserBefore,
        int expectedWinner, int expectedLoser)
    {
        var winner = CreatePlayer("winner", winnerBefore);
        var loser = CreatePlayer("loser", loserBefore);
        IEloCalculator calculator = new StandardEloCalculator();

        var (winnerElo, loserElo) = calculator.Calculate(winner, loser, 32);

        Assert.AreEqual(expectedWinner, winnerElo);
        Assert.AreEqual(expectedLoser, loserElo);
        Assert.AreEqual(winnerBefore, winner.Elo);
        Assert.AreEqual(loserBefore, loser.Elo);
    }

    private static User CreatePlayer(string nickname, int elo = 1200)
    {
        var (player, notification) = User.Create("Bruno", "Perez", $"{nickname}@mail.com", nickname,
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(player);
        typeof(User).GetProperty(nameof(User.Elo))!.SetValue(player, elo);
        return player;
    }

    [TestMethod]
    [DataRow(0, 1200, 1200)]
    [DataRow(16, 1208, 1192)]
    [DataRow(48, 1224, 1176)]
    [DataRow(64, 1232, 1168)]
    public void Should_ScaleEloChange_When_KFactorIsGiven(int kFactor, int expectedWinner, int expectedLoser)
    {
        var winner = CreatePlayer("winner");
        var loser = CreatePlayer("loser");
        IEloCalculator calculator = new StandardEloCalculator();

        var (winnerElo, loserElo) = calculator.Calculate(winner, loser, kFactor);

        Assert.AreEqual(expectedWinner, winnerElo);
        Assert.AreEqual(expectedLoser, loserElo);
    }
}
