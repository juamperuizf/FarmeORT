using BusinessLogic;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IDataAccess;
using Models;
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

    private static Skill CreateSkill()
    {
        var (skill, _) = Skill.Create("SKILL1", "Skill Uno", "Sample skill description", "Meme", 3);
        Assert.IsNotNull(skill);
        return skill;
    }

    [TestMethod]
    [DataRow("duplicate")]
    [DataRow("full")]
    [DataRow("requiredSkill")]
    [DataRow("closed")]
    public async Task Should_NotPersistEnrollment_When_RegistrationHasConflict(string scenario)
    {
        var player = CreateUser(Role.Player, "player1");
        var tournament = CreateTournament();
        GivenPlayerAndTournament(player, tournament);
        _enrollments.Setup(r => r.ExistsAcceptedAsync(player.Id, tournament.Id)).ReturnsAsync(scenario == "duplicate");
        _enrollments.Setup(r => r.CountAcceptedAsync(tournament.Id)).ReturnsAsync(scenario == "full" ? 4 : 0);
        if(scenario == "requiredSkill")
        {
            tournament.AddRequiredSkill(CreateSkill(), []);
        }

        if(scenario == "closed")
        {
            typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, TournamentStatus.InProgress);
        }

        var (enrollment, notification) = await CreateService().Enroll(player.Id, tournament.Id);

        Assert.IsNull(enrollment);
        Assert.IsTrue(notification.HasErrors);
        Assert.IsTrue(notification.Errors.All(error => error.Kind == NotificationErrorKind.Conflict));
        _enrollments.Verify(r => r.AddAsync(It.IsAny<Enrollment>()), Times.Never);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Should_ReturnNotFoundWithoutPersisting_When_EnrollmentReferenceIsMissing(bool missingPlayer)
    {
        var player = CreateUser(Role.Player, "player1");
        var tournament = CreateTournament();
        GivenPlayerAndTournament(player, tournament);
        if(missingPlayer)
        {
            _users.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync((User?)null);
        }
        else
        {
            _tournaments.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync((Tournament?)null);
        }

        var (enrollment, notification) = await CreateService().Enroll(player.Id, tournament.Id);

        Assert.IsNull(enrollment);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        _enrollments.Verify(r => r.AddAsync(It.IsAny<Enrollment>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_EnrollWithDeclaredRequiredSkill_When_PlayerHasRequiredDeclaration()
    {
        var player = CreateUser(Role.Player, "player1");
        var tournament = CreateTournament();
        var skill = CreateSkill();
        tournament.AddRequiredSkill(skill, []);
        GivenPlayerAndTournament(player, tournament);
        var (declaration, _) = PlayerSkill.Create(player, skill, 1, DateOnly.FromDateTime(DateTime.Today));
        Assert.IsNotNull(declaration);
        _playerSkills.Setup(r => r.GetByPlayerIdAsync(player.Id)).ReturnsAsync([declaration]);

        var (enrollment, notification) = await CreateService().Enroll(player.Id, tournament.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(enrollment);
        _enrollments.Verify(r => r.AddAsync(enrollment), Times.Once);
    }

    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public async Task Should_RestrictEnrollmentQuery_When_ActorRoleDefinesVisibility(Role role)
    {
        var actorId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var from = new DateTime(2026, 9, 1);
        var to = new DateTime(2026, 10, 1);
        EnrollmentFilter? captured = null;
        _enrollments.Setup(r => r.GetAllAsync(It.IsAny<EnrollmentFilter>()))
            .Callback<EnrollmentFilter>(filter => captured = filter).ReturnsAsync([]);

        var (enrollments, notification) = await CreateService().GetEnrollments(actorId, role,
            new GetEnrollmentsQuery(tournamentId, "Cancelled", from, to));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(enrollments);
        Assert.IsNotNull(captured);
        Assert.AreEqual(role == Role.Player ? actorId : (Guid?)null, captured.PlayerId);
        Assert.AreEqual(role == Role.Organizer ? actorId : (Guid?)null, captured.OrganizerId);
        Assert.AreEqual(tournamentId, captured.TournamentId);
        Assert.AreEqual(EnrollmentStatus.Cancelled, captured.Status);
        Assert.AreEqual(from, captured.DateFrom);
        Assert.AreEqual(to, captured.DateTo);
    }

    [TestMethod]
    [DataRow("unknown", false)]
    [DataRow("Accepted", true)]
    public async Task Should_RejectEnrollmentQuery_When_FiltersAreInvalid(string status, bool reversedDates)
    {
        var from = new DateTime(2026, 10, 1);
        var to = reversedDates ? from.AddDays(-1) : from.AddDays(1);

        var (enrollments, notification) = await CreateService().GetEnrollments(Guid.NewGuid(), Role.Player,
            new GetEnrollmentsQuery(status: status, dateFrom: from, dateTo: to));

        Assert.IsNull(enrollments);
        Assert.IsTrue(notification.HasErrors);
        Assert.IsTrue(notification.Errors.All(error => error.Kind == NotificationErrorKind.Validation));
        _enrollments.Verify(r => r.GetAllAsync(It.IsAny<EnrollmentFilter>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_RejectEnrollmentQuery_When_ActorRoleIsUnknown()
    {
        var (enrollments, notification) = await CreateService().GetEnrollments(Guid.NewGuid(), (Role)999,
            new GetEnrollmentsQuery());

        Assert.IsNull(enrollments);
        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors.Single().Kind);
        _enrollments.Verify(r => r.GetAllAsync(It.IsAny<EnrollmentFilter>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_CancelAndPersistEnrollment_When_PlayerOwnsAcceptedEnrollment()
    {
        var player = CreateUser(Role.Player, "player1");
        var enrollment = Enrollment.Create(player, CreateTournament(), DateTime.UtcNow, false, 0, []).Enrollment!;
        _enrollments.Setup(r => r.GetByIdAsync(enrollment.Id)).ReturnsAsync(enrollment);
        var service = CreateService();

        var (cancelled, notification) = await service.Cancel(player.Id, enrollment.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreSame(enrollment, cancelled);
        Assert.AreEqual(EnrollmentStatus.Cancelled, enrollment.Status);
        _enrollments.Verify(r => r.UpdateAsync(enrollment), Times.Once);
        Assert.AreEqual(1, _transactions.Executions);
    }

    [TestMethod]
    public async Task Should_RejectCancellation_When_PlayerDoesNotOwnEnrollment()
    {
        var player = CreateUser(Role.Player, "player1");
        var enrollment = Enrollment.Create(player, CreateTournament(), DateTime.UtcNow, false, 0, []).Enrollment!;
        _enrollments.Setup(r => r.GetByIdAsync(enrollment.Id)).ReturnsAsync(enrollment);

        var (cancelled, notification) = await CreateService().Cancel(Guid.NewGuid(), enrollment.Id);

        Assert.IsNull(cancelled);
        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors.Single().Kind);
        Assert.AreEqual(EnrollmentStatus.Accepted, enrollment.Status);
        _enrollments.Verify(r => r.UpdateAsync(It.IsAny<Enrollment>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnNotFound_When_CancelledEnrollmentDoesNotExist()
    {
        var (cancelled, notification) = await CreateService().Cancel(Guid.NewGuid(), Guid.NewGuid());

        Assert.IsNull(cancelled);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        _enrollments.Verify(r => r.UpdateAsync(It.IsAny<Enrollment>()), Times.Never);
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
