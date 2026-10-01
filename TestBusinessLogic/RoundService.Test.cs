using BusinessLogic;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IDataAccess;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class RoundServiceTests
{
    private readonly Mock<ITournamentRepository> _tournamentRepository = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();

    [TestMethod]
    public void Should_ReturnNotFound_When_RoundTournamentDoesNotExist()
    {
        var tournamentId = Guid.NewGuid();
        _tournamentRepository.Setup(repository => repository.GetById(tournamentId)).Returns((Tournament?)null);
        var service = new RoundService(_tournamentRepository.Object);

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
        var service = new RoundService(_tournamentRepository.Object);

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
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, organizer);
        Assert.IsNotNull(tournament);
        return tournament;
    }

    [TestMethod]
    public void Should_GenerateAndSaveRound_When_OwnerHasFullTournament()
    {
        var tournament = CreateTournament();
        var players = Enumerable.Range(1, 4).Select(number => CreatePlayer($"player{number}")).ToList();
        var enrollments = players.Select((player, index) =>
            Enrollment.Create(player, tournament, DateTime.UtcNow, false, index, []).Enrollment!).ToList();
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _enrollmentRepository.Setup(repository => repository.GetAcceptedByTournamentId(tournament.Id)).Returns(enrollments);
        var service = new RoundService(_tournamentRepository.Object);

        var (response, notification) = service.GenerateRound(tournament.Organizer.Id, tournament.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(response);
        Assert.AreEqual(1, response.RoundNumber);
        Assert.HasCount(2, response.Battles);
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        _tournamentRepository.Verify(repository => repository.AddRound(It.IsAny<Round>()), Times.Once);
        _tournamentRepository.Verify(repository => repository.Update(It.IsAny<Tournament>()), Times.Never);
    }

    private static User CreatePlayer(string nickname)
    {
        var (player, _) = User.Create("Ana", "Gomez", $"{nickname}@mail.com", nickname,
            "hashed-value", new DateOnly(1990, 1, 1), Role.Player);
        Assert.IsNotNull(player);
        return player;
    }
}
