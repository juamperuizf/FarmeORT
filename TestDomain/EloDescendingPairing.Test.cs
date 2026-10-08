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

    [TestMethod]
    public void Should_BreakEloTiesById_When_PlayersHaveEqualElo()
    {
        var highest = CreatePlayer("highest", 1900);
        var firstTied = CreatePlayer("firstTied", 1800,
            Guid.Parse("00000000-0000-0000-0000-000000000002"));
        var secondTied = CreatePlayer("secondTied", 1800,
            Guid.Parse("00000000-0000-0000-0000-000000000003"));
        var lowest = CreatePlayer("lowest", 1200);
        IMatchmakingStrategy strategy = new EloDescendingPairing();

        var pairs = strategy.Pair([highest, secondTied, lowest, firstTied]);

        Assert.HasCount(2, pairs);
        Assert.AreSame(highest, pairs[0].PlayerA);
        Assert.AreSame(lowest, pairs[0].PlayerB);
        Assert.AreSame(firstTied, pairs[1].PlayerA);
        Assert.AreSame(secondTied, pairs[1].PlayerB);
    }

    [TestMethod]
    public void Should_ReturnSamePairs_When_InputOrderChanges()
    {
        var first = CreatePlayer("first", 1200, Guid.Parse("00000000-0000-0000-0000-000000000001"));
        var second = CreatePlayer("second", 1200, Guid.Parse("00000000-0000-0000-0000-000000000002"));
        var third = CreatePlayer("third", 1200, Guid.Parse("00000000-0000-0000-0000-000000000003"));
        var fourth = CreatePlayer("fourth", 1200, Guid.Parse("00000000-0000-0000-0000-000000000004"));
        IMatchmakingStrategy strategy = new EloDescendingPairing();

        var pairs = strategy.Pair([third, first, fourth, second]);
        var reorderedPairs = strategy.Pair([second, fourth, first, third]);

        Assert.HasCount(2, pairs);
        Assert.HasCount(2, reorderedPairs);
        Assert.AreSame(first, pairs[0].PlayerA);
        Assert.AreSame(fourth, pairs[0].PlayerB);
        Assert.AreSame(second, pairs[1].PlayerA);
        Assert.AreSame(third, pairs[1].PlayerB);
        for(var index = 0; index < pairs.Count; index++)
        {
            Assert.AreSame(pairs[index].PlayerA, reorderedPairs[index].PlayerA);
            Assert.AreSame(pairs[index].PlayerB, reorderedPairs[index].PlayerB);
        }
    }

    [TestMethod]
    public void Should_PreservePlayers_When_Pairing()
    {
        var players = new List<User>
        {
            CreatePlayer("second", 1800),
            CreatePlayer("fourth", 1200),
            CreatePlayer("first", 1900),
            CreatePlayer("third", 1500),
        };
        var originalOrder = players.ToArray();
        var originalElos = players.Select(player => player.Elo).ToArray();
        var originalIds = players.Select(player => player.Id).ToArray();
        IMatchmakingStrategy strategy = new EloDescendingPairing();

        var pairs = strategy.Pair(players);

        Assert.HasCount(2, pairs);
        CollectionAssert.AreEqual(originalOrder, players.ToArray());
        CollectionAssert.AreEqual(originalElos, players.Select(player => player.Elo).ToArray());
        CollectionAssert.AreEqual(originalIds, players.Select(player => player.Id).ToArray());
    }

    [TestMethod]
    [DataRow(4)]
    [DataRow(64)]
    public void Should_IncludeEachPlayerOnce_When_PairingEligibleRound(int playerCount)
    {
        var players = Enumerable.Range(0, playerCount)
            .Select(index => CreatePlayer($"player{index}", 1200 + index)).ToList();
        IMatchmakingStrategy strategy = new EloDescendingPairing();

        var pairs = strategy.Pair(players);
        var pairedPlayers = pairs.SelectMany(pair => new[] { pair.PlayerA, pair.PlayerB }).ToArray();

        Assert.HasCount(playerCount / 2, pairs);
        CollectionAssert.AreEquivalent(players.ToArray(), pairedPlayers);
    }

    private static User CreatePlayer(string nickname, int elo, Guid? id = null)
    {
        var (player, notification) = User.Create("Bruno", "Perez", $"{nickname}@mail.com", nickname,
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(player);
        typeof(User).GetProperty(nameof(User.Elo))!.SetValue(player, elo);
        if(id is not null)
        {
            typeof(User).GetProperty(nameof(User.Id))!.SetValue(player, id.Value);
        }

        return player;
    }
}
