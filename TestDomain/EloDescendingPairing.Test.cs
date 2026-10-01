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

    [TestMethod]
    public void Should_PairOppositeEnds_When_PlayersHaveDifferentElo()
    {
        var first = CreatePlayer("first", 1900);
        var second = CreatePlayer("second", 1800);
        var third = CreatePlayer("third", 1700);
        var fourth = CreatePlayer("fourth", 1600);
        var fifth = CreatePlayer("fifth", 1500);
        var sixth = CreatePlayer("sixth", 1400);
        var seventh = CreatePlayer("seventh", 1300);
        var eighth = CreatePlayer("eighth", 1200);
        IMatchmakingStrategy strategy = new EloDescendingPairing();

        var pairs = strategy.Pair([fourth, third, seventh, first, eighth, fifth, sixth, second]);

        Assert.HasCount(4, pairs);
        Assert.AreSame(first, pairs[0].PlayerA);
        Assert.AreSame(eighth, pairs[0].PlayerB);
        Assert.AreSame(second, pairs[1].PlayerA);
        Assert.AreSame(seventh, pairs[1].PlayerB);
        Assert.AreSame(third, pairs[2].PlayerA);
        Assert.AreSame(sixth, pairs[2].PlayerB);
        Assert.AreSame(fourth, pairs[3].PlayerA);
        Assert.AreSame(fifth, pairs[3].PlayerB);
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
