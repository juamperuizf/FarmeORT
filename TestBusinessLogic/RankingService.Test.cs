using BusinessLogic;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IDataAccess;
using Models;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class RankingServiceTests
{
    private readonly Mock<IRankingRepository> _rankings = new();
    private readonly Mock<ITournamentRepository> _tournaments = new();

    [TestMethod]
    public void Should_ReturnPositionedRankingWithDefaultTop_When_QueryHasNoFilters()
    {
        _rankings.Setup(repository => repository.GetStandings(It.Is<RankingFilter>(filter =>
                filter.Top == 10 && filter.TournamentId == null)))
            .Returns([
                new PlayerStanding("alpha", 1250, 3, 1),
                new PlayerStanding("beta", 1200, 0, 0),
                new PlayerStanding("gamma", 1150, 1, 3),
            ]);

        var (ranking, notification) = CreateService().GetRanking(new GetRankingQuery());

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(ranking);
        Assert.HasCount(3, ranking);
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, ranking.Select(entry => entry.Position).ToArray());
        CollectionAssert.AreEqual(new[] { "alpha", "beta", "gamma" }, ranking.Select(entry => entry.Nickname).ToArray());
        CollectionAssert.AreEqual(new[] { 1250, 1200, 1150 }, ranking.Select(entry => entry.Elo).ToArray());
        CollectionAssert.AreEqual(new[] { 3, 0, 1 }, ranking.Select(entry => entry.Wins).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 0, 3 }, ranking.Select(entry => entry.Losses).ToArray());
        _rankings.VerifyAll();
    }

    [TestMethod]
    public void Should_PassRequestedTopToRepository_When_QueryHasTop()
    {
        _rankings.Setup(repository => repository.GetStandings(It.Is<RankingFilter>(filter =>
                filter.Top == 3 && filter.TournamentId == null)))
            .Returns([new PlayerStanding("alpha", 1250, 3, 1)]);

        var (ranking, notification) = CreateService().GetRanking(new GetRankingQuery(3));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(ranking);
        Assert.AreEqual("alpha", ranking.Single().Nickname);
        _rankings.VerifyAll();
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void Should_ReturnValidationError_When_TopIsLessThanOne(int top)
    {
        var (ranking, notification) = CreateService().GetRanking(new GetRankingQuery(top));

        Assert.IsNull(ranking);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors.Single().Kind);
        _rankings.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_RankingTournamentDoesNotExist()
    {
        var tournamentId = Guid.NewGuid();
        _tournaments.Setup(repository => repository.GetById(tournamentId)).Returns((Tournament?)null);

        var (ranking, notification) = CreateService().GetRanking(new GetRankingQuery(tournamentId: tournamentId));

        Assert.IsNull(ranking);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        _rankings.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Should_PassTournamentToRepository_When_TournamentExists()
    {
        var organizer = User.Create("Ana", "Gomez", "organizer@mail.com", "organizer", "hashed-value",
            new DateOnly(1990, 1, 1), Role.Organizer).User!;
        var tournament = Tournament.Create("TORNEO1", "Copa FarmeORT", "Tournament description for a ranking",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(14), 4, organizer, EloRule.StandardId).Tournament!;
        _tournaments.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _rankings.Setup(repository => repository.GetStandings(It.Is<RankingFilter>(filter =>
                filter.Top == 4 && filter.TournamentId == tournament.Id)))
            .Returns([new PlayerStanding("alpha", 1250, 2, 0)]);

        var (ranking, notification) = CreateService().GetRanking(new GetRankingQuery(4, tournament.Id));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(ranking);
        Assert.AreEqual("alpha", ranking.Single().Nickname);
        _rankings.VerifyAll();
    }

    private RankingService CreateService()
    {
        return new RankingService(_rankings.Object, _tournaments.Object);
    }
}
