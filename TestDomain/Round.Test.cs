using Domain.Battles;
using Domain.Entities;
using Domain.Enums;
using Domain.Matchmaking;
using Moq;

namespace TestDomain;

[TestClass]
public class RoundTests
{
    private readonly Mock<IRandomPlayerSelector> _randomPlayerSelector = new(MockBehavior.Strict);

    [TestMethod]
    public void Should_CreatePendingBattles_When_FirstRoundHasFullCapacity()
    {
        var tournament = CreateTournament();
        var players = CreatePlayers();
        var strategy = new Mock<IMatchmakingStrategy>(MockBehavior.Strict);
        strategy.Setup(matchmaking => matchmaking.Pair(It.Is<IReadOnlyList<User>>(input => input.SequenceEqual(players))))
            .Returns([new PlayerPair(players[0], players[3]), new PlayerPair(players[1], players[2])]);

        var (round, notification) = tournament.GenerateRound(players, strategy.Object, _randomPlayerSelector.Object);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(round);
        Assert.AreNotEqual(Guid.Empty, round.Id);
        Assert.AreSame(tournament, round.Tournament);
        Assert.AreEqual(1, round.Number);
        Assert.AreSame(round, tournament.Rounds.Single());
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        Assert.AreEqual(2, round.Battles.Count);
        Assert.AreSame(players[0], round.Battles[0].PlayerA);
        Assert.AreSame(players[3], round.Battles[0].PlayerB);
        Assert.AreSame(players[1], round.Battles[1].PlayerA);
        Assert.AreSame(players[2], round.Battles[1].PlayerB);
        foreach(var battle in round.Battles)
        {
            Assert.AreNotEqual(Guid.Empty, battle.Id);
            Assert.AreSame(round, battle.Round);
            Assert.AreEqual(BattleStatus.Pending, battle.Status);
            Assert.AreSame(battle.PlayerA, battle.StartingPlayer);
            Assert.AreSame(battle.StartingPlayer, battle.CurrentPlayer);
            Assert.IsNull(battle.Winner);
        }

        Assert.AreEqual(2, round.Battles.Select(battle => battle.Id).Distinct().Count());
        strategy.VerifyAll();
    }

    private static Tournament CreateTournament(int capacity = 4)
    {
        var (organizer, _) = User.Create("Ana", "Gomez", "organizer@mail.com", "organizer",
            "hashed-value", new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(organizer);
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), capacity, organizer, EloRule.StandardId);
        Assert.IsNotNull(tournament);
        return tournament;
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(3)]
    [DataRow(5)]
    public void Should_RejectFirstRound_When_AcceptedCountDiffersFromCapacity(int acceptedCount)
    {
        var tournament = CreateTournament();

        var (round, notification) = tournament.GenerateRound(CreatePlayers(acceptedCount),
            new EloDescendingPairing(), _randomPlayerSelector.Object);

        Assert.IsNull(round);
        Assert.IsTrue(notification.HasErrors);
        Assert.IsTrue(notification.Errors.All(error => error.Kind == Domain.Shared.Validation.NotificationErrorKind.Conflict));
        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
        Assert.AreEqual(0, tournament.Rounds.Count);
        _randomPlayerSelector.Verify(selector => selector.Select(It.IsAny<User>(), It.IsAny<User>()), Times.Never);
    }

    private static IReadOnlyList<User> CreatePlayers(int count = 4)
    {
        return Enumerable.Range(1, count).Select(number => CreatePlayer($"player{number}", 2000 - (number * 10))).ToList();
    }

    [TestMethod]
    [DataRow(TournamentStatus.Finished)]
    [DataRow(TournamentStatus.Cancelled)]
    public void Should_RejectRound_When_TournamentIsClosed(TournamentStatus status)
    {
        var tournament = CreateTournament();
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);

        var (round, notification) = tournament.GenerateRound(CreatePlayers(), new EloDescendingPairing(),
            _randomPlayerSelector.Object);

        Assert.IsNull(round);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(status, tournament.Status);
        Assert.AreEqual(0, tournament.Rounds.Count);
    }

    private static User CreatePlayer(string nickname, int elo)
    {
        var (player, _) = User.Create("Ana", "Gomez", $"{nickname}@mail.com", nickname,
            "hashed-value", new DateOnly(1990, 1, 1), Role.Player);
        Assert.IsNotNull(player);
        typeof(User).GetProperty(nameof(User.Elo))!.SetValue(player, elo);
        return player;
    }

    [TestMethod]
    [DataRow(BattleStatus.Pending)]
    [DataRow(BattleStatus.Arbitration)]
    public void Should_RejectRound_When_PreviousRoundHasUnresolvedBattles(BattleStatus status)
    {
        var tournament = CreateTournament();
        var players = CreatePlayers();
        var first = tournament.GenerateRound(players, new EloDescendingPairing(), _randomPlayerSelector.Object).Round!;
        foreach(var battle in first.Battles)
        {
            typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, status);
        }

        var (round, notification) = tournament.GenerateRound(players.Take(2).ToList(), new EloDescendingPairing(),
            _randomPlayerSelector.Object);

        Assert.IsNull(round);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(1, tournament.Rounds.Count);
        Assert.AreSame(first, tournament.Rounds.Single());
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        Assert.IsTrue(first.Battles.All(battle => battle.Status == status));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(3)]
    public void Should_RejectLaterRound_When_RemainingCountCannotBePaired(int remainingCount)
    {
        var tournament = CreateTournament();
        var players = CreatePlayers();
        var first = tournament.GenerateRound(players, new EloDescendingPairing(), _randomPlayerSelector.Object).Round!;
        foreach(var battle in first.Battles)
        {
            typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, BattleStatus.Finished);
        }

        var (round, notification) = tournament.GenerateRound(players.Take(remainingCount).ToList(),
            new EloDescendingPairing(), _randomPlayerSelector.Object);

        Assert.IsNull(round);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(1, tournament.Rounds.Count);
    }

    [TestMethod]
    public void Should_AskToFinishTheTournament_When_OnlyOneAcceptedPlayerRemains()
    {
        var tournament = CreateTournament();
        var players = CreatePlayers();
        var first = tournament.GenerateRound(players, new EloDescendingPairing(), _randomPlayerSelector.Object).Round!;
        foreach(var battle in first.Battles)
        {
            typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, BattleStatus.Finished);
        }

        var (round, notification) = tournament.GenerateRound(players.Take(1).ToList(),
            new EloDescendingPairing(), _randomPlayerSelector.Object);

        Assert.IsNull(round);
        Assert.AreEqual(1, notification.Errors.Count);
        Assert.AreEqual("Only one accepted player remains. Finish the tournament to register the champion.",
            notification.Errors[0].Message);
        Assert.AreEqual(Domain.Shared.Validation.NotificationErrorKind.Conflict, notification.Errors[0].Kind);
    }

    [TestMethod]
    public void Should_NumberNextRound_When_PreviousBattlesAreResolved()
    {
        var tournament = CreateTournament();
        var players = CreatePlayers();
        var first = tournament.GenerateRound(players, new EloDescendingPairing(), _randomPlayerSelector.Object).Round!;
        foreach(var battle in first.Battles)
        {
            typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, BattleStatus.Finished);
        }

        var (round, notification) = tournament.GenerateRound(players.Take(2).ToList(), new EloDescendingPairing(),
            _randomPlayerSelector.Object);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(round);
        Assert.AreEqual(2, round.Number);
        Assert.AreEqual(2, tournament.Rounds.Count);
        Assert.AreEqual(1, round.Battles.Count);
        Assert.AreSame(players[0], round.Battles[0].PlayerA);
        Assert.AreSame(players[1], round.Battles[0].PlayerB);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Should_UseRandomSelection_When_BattlePlayersHaveEqualElo(bool choosePlayerA)
    {
        var tournament = CreateTournament();
        var players = CreatePlayers();
        typeof(User).GetProperty(nameof(User.Elo))!.SetValue(players[3], players[0].Elo);
        var chosen = choosePlayerA ? players[0] : players[3];
        _randomPlayerSelector.Setup(selector => selector.Select(players[0], players[3])).Returns(chosen);
        var strategy = new Mock<IMatchmakingStrategy>();
        strategy.Setup(matchmaking => matchmaking.Pair(It.IsAny<IReadOnlyList<User>>()))
            .Returns([new PlayerPair(players[0], players[3]), new PlayerPair(players[1], players[2])]);

        var (round, notification) = tournament.GenerateRound(players, strategy.Object, _randomPlayerSelector.Object);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(round);
        Assert.AreSame(chosen, round.Battles[0].StartingPlayer);
        Assert.AreSame(chosen, round.Battles[0].CurrentPlayer);
        _randomPlayerSelector.Verify(selector => selector.Select(players[0], players[3]), Times.Once);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Should_StartWithHigherElo_When_PairOrderChanges(bool higherPlayerIsA)
    {
        var tournament = CreateTournament();
        var players = CreatePlayers();
        var firstPair = higherPlayerIsA ? new PlayerPair(players[0], players[3]) : new PlayerPair(players[3], players[0]);
        var strategy = new Mock<IMatchmakingStrategy>();
        strategy.Setup(matchmaking => matchmaking.Pair(It.IsAny<IReadOnlyList<User>>()))
            .Returns([firstPair, new PlayerPair(players[1], players[2])]);

        var (round, notification) = tournament.GenerateRound(players, strategy.Object, _randomPlayerSelector.Object);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(round);
        Assert.AreSame(players[0], round.Battles[0].StartingPlayer);
        Assert.AreSame(players[0], round.Battles[0].CurrentPlayer);
        _randomPlayerSelector.Verify(selector => selector.Select(It.IsAny<User>(), It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Should_RejectRound_When_ParticipantsAreNotDistinctPlayers(bool duplicatePlayer)
    {
        var tournament = CreateTournament();
        var players = CreatePlayers().ToList();
        players[3] = duplicatePlayer ? players[0] : tournament.Organizer;

        var (round, notification) = tournament.GenerateRound(players, new EloDescendingPairing(),
            _randomPlayerSelector.Object);

        Assert.IsNull(round);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
        Assert.AreEqual(0, tournament.Rounds.Count);
    }

    [TestMethod]
    public void Should_CancelOnlyUnresolvedBattles_When_TournamentIsCancelled()
    {
        var tournament = CreateTournament(8);
        var round = tournament.GenerateRound(CreatePlayers(8), new EloDescendingPairing(), _randomPlayerSelector.Object).Round!;
        var statuses = new[] { BattleStatus.Pending, BattleStatus.Arbitration, BattleStatus.Finished, BattleStatus.Cancelled };
        for(var index = 0; index < statuses.Length; index++)
        {
            typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(round.Battles[index], statuses[index]);
        }

        typeof(Battle).GetProperty(nameof(Battle.Winner))!.SetValue(round.Battles[2], round.Battles[2].PlayerA);

        var notification = tournament.Cancel([]);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(TournamentStatus.Cancelled, tournament.Status);
        CollectionAssert.AreEqual(new[] { BattleStatus.Cancelled, BattleStatus.Cancelled, BattleStatus.Finished, BattleStatus.Cancelled },
            round.Battles.Select(battle => battle.Status).ToArray());
        Assert.AreSame(round.Battles[2].PlayerA, round.Battles[2].Winner);
    }

    [TestMethod]
    [DataRow(4)]
    [DataRow(64)]
    public void Should_GenerateFullRound_When_CapacityIsAtAllowedBoundary(int capacity)
    {
        var tournament = CreateTournament(capacity);
        var players = CreatePlayers(capacity);

        var (round, notification) = tournament.GenerateRound(players, new EloDescendingPairing(), _randomPlayerSelector.Object);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(round);
        Assert.AreEqual(capacity / 2, round.Battles.Count);
        CollectionAssert.AreEquivalent(players.ToArray(), round.Battles.SelectMany(battle =>
            new[] { battle.PlayerA, battle.PlayerB }).ToArray());
    }
}
