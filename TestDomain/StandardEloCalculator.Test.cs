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

        var (winnerElo, loserElo) = calculator.Calculate(winner, loser);

        Assert.AreEqual(1216, winnerElo);
        Assert.AreEqual(1184, loserElo);
        Assert.AreEqual(1200, winner.Elo);
        Assert.AreEqual(1200, loser.Elo);
    }

    private static User CreatePlayer(string nickname)
    {
        var (player, notification) = User.Create("Bruno", "Perez", $"{nickname}@mail.com", nickname,
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(player);
        return player;
    }
}
