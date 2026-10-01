using Domain.Entities;
using Domain.Enums;
using Domain.Matchmaking;

namespace TestDomain;

[TestClass]
public class EloDescendingPairingTest
{
    [TestMethod]
    public void Should_PairHighestWithLowest_When_TwoPlayersRemain()
    {
        var lowerEloPlayer = CreatePlayer("lower", 1200);
        var higherEloPlayer = CreatePlayer("higher", 1900);
        IMatchmakingStrategy strategy = new EloDescendingPairing();

        var pairs = strategy.Pair([lowerEloPlayer, higherEloPlayer]);

        Assert.HasCount(1, pairs);
        Assert.AreSame(higherEloPlayer, pairs[0].PlayerA);
        Assert.AreSame(lowerEloPlayer, pairs[0].PlayerB);
    }

    private static User CreatePlayer(string nickname, int elo)
    {
        var (player, notification) = User.Create("Bruno", "Perez", $"{nickname}@mail.com", nickname,
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(player);
        typeof(User).GetProperty(nameof(User.Elo))!.SetValue(player, elo);
        return player;
    }
}
