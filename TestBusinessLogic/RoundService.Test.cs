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
}
