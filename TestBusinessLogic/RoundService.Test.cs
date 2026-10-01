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
}
