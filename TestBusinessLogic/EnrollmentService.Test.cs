using BusinessLogic;
using Domain.Entities;
using Domain.Enums;
using IDataAccess;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class EnrollmentServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ITournamentRepository> _tournaments = new();
    private readonly Mock<IPlayerSkillRepository> _playerSkills = new();
    private readonly Mock<IEnrollmentRepository> _enrollments = new();
    private readonly TransactionRunnerStub _transactions = new();

    private static User CreateUser(Role role, string nickname)
    {
        var (user, _) = User.Create("Ana", "Gomez", $"{nickname}@mail.com", nickname, "hashed-value",
            new DateOnly(1990, 1, 1), role);
        Assert.IsNotNull(user);
        return user;
    }

    private static Tournament CreateTournament()
    {
        var organizer = CreateUser(Role.Organizer, "organizer1");
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Sample tournament description",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, organizer);
        Assert.IsNotNull(tournament);
        return tournament;
    }

    private EnrollmentService CreateService()
    {
        return new EnrollmentService(_users.Object, _tournaments.Object, _playerSkills.Object, _enrollments.Object,
            _transactions);
    }

    private void GivenPlayerAndTournament(User player, Tournament tournament)
    {
        _users.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);
        _tournaments.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        _playerSkills.Setup(r => r.GetByPlayerIdAsync(player.Id)).ReturnsAsync([]);
    }

    [TestMethod]
    public async Task Should_CreateAndPersistEnrollment_When_PlayerEnrollsInOpenTournament()
    {
        var player = CreateUser(Role.Player, "player1");
        var tournament = CreateTournament();
        GivenPlayerAndTournament(player, tournament);
        var service = CreateService();
        var before = DateTime.UtcNow;

        var (enrollment, notification) = await service.Enroll(player.Id, tournament.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(enrollment);
        Assert.AreEqual(player.Id, enrollment.Player.Id);
        Assert.AreEqual(tournament.Id, enrollment.Tournament.Id);
        Assert.AreEqual(EnrollmentStatus.Accepted, enrollment.Status);
        Assert.IsTrue(enrollment.RegisteredAt >= before && enrollment.RegisteredAt <= DateTime.UtcNow);
        _enrollments.Verify(r => r.AddAsync(enrollment), Times.Once);
        Assert.AreEqual(1, _transactions.Executions);
    }
}
