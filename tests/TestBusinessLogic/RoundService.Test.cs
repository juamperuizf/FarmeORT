using BusinessLogic;
using Domain.Battles;
using Domain.Entities;
using Domain.Enums;
using Domain.Matchmaking;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class RoundServiceTests
{
    private readonly Mock<ITournamentRepository> _tournamentRepository = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();
    private readonly Mock<IMatchmakingStrategy> _matchmakingStrategy = new(MockBehavior.Strict);
    private readonly Mock<IRandomPlayerSelector> _randomPlayerSelector = new(MockBehavior.Strict);
    private readonly Mock<IAuditTrail> _auditTrail = new(MockBehavior.Strict);

    [TestMethod]
    public void Should_ReturnNotFound_When_RoundTournamentDoesNotExist()
    {
        var tournamentId = Guid.NewGuid();
        _tournamentRepository.Setup(repository => repository.GetById(tournamentId)).Returns((Tournament?)null);
        var service = CreateService();

        var (response, notification) = service.GenerateRound(Guid.NewGuid(), tournamentId);

        Assert.IsNull(response);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
    }

    [TestMethod]
    public void Should_ReturnForbidden_When_OrganizerDoesNotOwnRoundTournament()
    {
        var tournament = CreateTournament();
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        var service = CreateService();

        var (response, notification) = service.GenerateRound(Guid.NewGuid(), tournament.Id);

        Assert.IsNull(response);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors.Single().Kind);
        _tournamentRepository.Verify(repository => repository.Update(It.IsAny<Tournament>()), Times.Never);
    }

    private static Tournament CreateTournament()
    {
        var (organizer, _) = User.Create("Ana", "Gomez", "organizer@mail.com", "organizer",
            "hashed-value", new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(organizer);
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, organizer, EloRule.StandardId);
        Assert.IsNotNull(tournament);
        return tournament;
    }

    [TestMethod]
    public void Should_GenerateAndSaveRound_When_OwnerHasFullTournament()
    {
        var tournament = CreateTournament();
        _auditTrail.Setup(audit => audit.Record(AuditedEntity.Tournament, tournament.Id, It.IsAny<string>(),
            tournament.Organizer.Id));
        var players = Enumerable.Range(1, 4).Select(number => CreatePlayer($"player{number}")).ToList();
        var enrollments = players.Select((player, index) =>
            Enrollment.Create(player, tournament, DateTime.UtcNow, false, index, []).Enrollment!).ToList();
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _enrollmentRepository.Setup(repository => repository.GetAcceptedByTournamentId(tournament.Id)).Returns(enrollments);
        _matchmakingStrategy.Setup(strategy => strategy.Pair(It.Is<IReadOnlyList<User>>(input => input.SequenceEqual(players))))
            .Returns([new PlayerPair(players[0], players[3]), new PlayerPair(players[1], players[2])]);
        _randomPlayerSelector.Setup(selector => selector.Select(It.IsAny<User>(), It.IsAny<User>()))
            .Returns((User playerA, User _) => playerA);
        var service = CreateService();

        var (response, notification) = service.GenerateRound(tournament.Organizer.Id, tournament.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(response);
        Assert.AreEqual(1, response.RoundNumber);
        Assert.HasCount(2, response.Battles);
        Assert.AreEqual(tournament.Rounds[0].Battles[0].Id, response.Battles[0].Id);
        Assert.AreEqual("player1", response.Battles[0].PlayerANickname);
        Assert.AreEqual("player4", response.Battles[0].PlayerBNickname);
        Assert.AreEqual("player1", response.Battles[0].StartingPlayerNickname);
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        _tournamentRepository.Verify(repository => repository.AddRound(It.IsAny<Round>()), Times.Once);
        _tournamentRepository.Verify(repository => repository.Update(It.IsAny<Tournament>()), Times.Never);
        _matchmakingStrategy.VerifyAll();
        _enrollmentRepository.VerifyAll();
    }

    private static User CreatePlayer(string nickname)
    {
        var (player, _) = User.Create("Ana", "Gomez", $"{nickname}@mail.com", nickname,
            "hashed-value", new DateOnly(1990, 1, 1), Role.Player);
        Assert.IsNotNull(player);
        return player;
    }

    private RoundService CreateService()
    {
        return new RoundService(_tournamentRepository.Object, _enrollmentRepository.Object,
            _matchmakingStrategy.Object, _randomPlayerSelector.Object, _auditTrail.Object);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(3)]
    public void Should_NotSaveRound_When_DomainRejectsCapacity(int acceptedCount)
    {
        var tournament = CreateTournament();
        var enrollments = Enumerable.Range(1, acceptedCount).Select((number, index) =>
            Enrollment.Create(CreatePlayer($"player{number}"), tournament, DateTime.UtcNow, false, index, []).Enrollment!).ToList();
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _enrollmentRepository.Setup(repository => repository.GetAcceptedByTournamentId(tournament.Id)).Returns(enrollments);

        var (response, notification) = CreateService().GenerateRound(tournament.Organizer.Id, tournament.Id);

        Assert.IsNull(response);
        Assert.IsTrue(notification.HasErrors);
        Assert.IsTrue(notification.Errors.All(error => error.Kind == NotificationErrorKind.Conflict));
        _tournamentRepository.Verify(repository => repository.AddRound(It.IsAny<Round>()), Times.Never);
    }

    private (Tournament Tournament, List<User> Players) PrepareFullTournament()
    {
        var tournament = CreateTournament();
        var players = Enumerable.Range(1, 4).Select(number => CreatePlayer($"player{number}")).ToList();
        var enrollments = players.Select((player, index) =>
            Enrollment.Create(player, tournament, DateTime.UtcNow, false, index, []).Enrollment!).ToList();
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _enrollmentRepository.Setup(repository => repository.GetAcceptedByTournamentId(tournament.Id))
            .Returns(() => enrollments.Where(enrollment => enrollment.Status == EnrollmentStatus.Accepted).ToList());
        _matchmakingStrategy.Setup(strategy => strategy.Pair(It.IsAny<IReadOnlyList<User>>()))
            .Returns((IReadOnlyList<User> input) => input.Chunk(2)
                .Select(pair => new PlayerPair(pair[0], pair[1])).ToList());
        _randomPlayerSelector.Setup(selector => selector.Select(It.IsAny<User>(), It.IsAny<User>()))
            .Returns((User playerA, User _) => playerA);
        return (tournament, players);
    }

    [TestMethod]
    public void Should_RecordTournamentStartBeforeSaving_When_FirstRoundIsGenerated()
    {
        var (tournament, _) = PrepareFullTournament();
        var calls = new List<string>();
        _auditTrail.Setup(audit => audit.Record(AuditedEntity.Tournament, tournament.Id,
                "First round generated. Tournament started.", tournament.Organizer.Id))
            .Callback(() => calls.Add("record"));
        _tournamentRepository.Setup(repository => repository.AddRound(It.IsAny<Round>()))
            .Callback(() => calls.Add("save"));

        var (response, notification) = CreateService().GenerateRound(tournament.Organizer.Id, tournament.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(1, response!.RoundNumber);
        CollectionAssert.AreEqual(new[] { "record", "save" }, calls);
        _auditTrail.VerifyAll();
    }

    [TestMethod]
    public void Should_SaveWithoutRecording_When_LaterRoundIsGenerated()
    {
        var (tournament, players) = PrepareFullTournament();
        var firstRound = tournament.GenerateRound(players, _matchmakingStrategy.Object, _randomPlayerSelector.Object)
            .Round!;
        foreach(var battle in firstRound.Battles)
        {
            typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, BattleStatus.Finished);
            var loser = tournament.Enrollments.Single(enrollment => enrollment.Player.Id == battle.PlayerB.Id);
            Assert.IsFalse(loser.Eliminate().HasErrors);
        }

        var (response, notification) = CreateService().GenerateRound(tournament.Organizer.Id, tournament.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(2, response!.RoundNumber);
        _tournamentRepository.Verify(repository => repository.AddRound(It.IsAny<Round>()), Times.Once);
        _auditTrail.Verify(audit => audit.Record(It.IsAny<AuditedEntity>(), It.IsAny<Guid>(), It.IsAny<string>(),
            It.IsAny<Guid>()), Times.Never);
    }
}
