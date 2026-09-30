using BusinessLogic;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IDataAccess;
using Models;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class RequiredSkillServiceTests
{
    private readonly Mock<ITournamentRepository> _tournamentRepository = new();
    private readonly Mock<ISkillRepository> _skillRepository = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();
    private readonly TransactionRunnerStub _transactions = new();

    private static User CreateUser(string email, string nickname, Role role)
    {
        var (user, _) = User.Create("Ana", "Gomez", email, nickname, "hashed-value", new DateOnly(1990, 1, 1), role);
        Assert.IsNotNull(user);
        return user;
    }

    private static Tournament CreateTournament(User organizer)
    {
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer);
        Assert.IsNotNull(tournament);
        return tournament;
    }

    private static Skill CreateSkill(string code = "SIXSEVEN")
    {
        var (skill, _) = Skill.Create(code, "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        return skill;
    }

    private RequiredSkillService CreateService()
    {
        return new RequiredSkillService(_tournamentRepository.Object, _skillRepository.Object,
            _enrollmentRepository.Object, _transactions);
    }

    private void GivenTournamentAndSkill(Tournament tournament, Skill skill, IReadOnlyList<User>? playersWithoutSkill = null)
    {
        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        _skillRepository.Setup(r => r.GetByIdAsync(skill.Id)).ReturnsAsync(skill);
        _enrollmentRepository.Setup(r => r.GetAcceptedPlayersWithoutSkillAsync(tournament.Id, skill.Id))
            .ReturnsAsync(playersWithoutSkill ?? []);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Should_ReadAndWriteRequiredSkillsInTransaction_When_OrganizerModifiesRequirements(bool remove)
    {
        var organizer = CreateUser("ana@mail.com", "anag", Role.Organizer);
        var tournament = CreateTournament(organizer);
        var skill = CreateSkill();
        GivenTournamentAndSkill(tournament, skill);
        if(remove)
        {
            tournament.AddRequiredSkill(skill, []);
        }

        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id))
            .Callback(() => Assert.IsTrue(_transactions.IsExecuting)).ReturnsAsync(tournament);
        _tournamentRepository.Setup(r => r.UpdateAsync(tournament))
            .Callback(() => Assert.IsTrue(_transactions.IsExecuting)).Returns(Task.CompletedTask);
        var service = CreateService();

        var notification = remove
            ? await service.RemoveRequiredSkill(organizer.Id, tournament.Id, skill.Id)
            : (await service.AddRequiredSkill(organizer.Id, tournament.Id, new RequiredSkillRequest(skill.Id))).Notification;

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(1, _transactions.Executions);
        _tournamentRepository.Verify(r => r.UpdateAsync(tournament), Times.Once);
    }

    [TestMethod]
    public async Task Should_AddRequiredSkillAndPersist_When_OrganizerOwnsOpenTournament()
    {
        var organizer = CreateUser("ana@mail.com", "anag", Role.Organizer);
        var tournament = CreateTournament(organizer);
        var skill = CreateSkill();
        GivenTournamentAndSkill(tournament, skill);
        var service = CreateService();

        var (skills, notification) = await service.AddRequiredSkill(organizer.Id, tournament.Id,
            new RequiredSkillRequest(skill.Id));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(skills);
        CollectionAssert.AreEqual(new[] { skill }, skills.ToArray());
        CollectionAssert.AreEqual(new[] { skill }, tournament.RequiredSkills.ToArray());
        _tournamentRepository.Verify(r => r.UpdateAsync(tournament), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnNotFoundAndNotPersist_When_TournamentDoesNotExistOnAdd()
    {
        var service = CreateService();

        var (skills, notification) = await service.AddRequiredSkill(Guid.NewGuid(), Guid.NewGuid(),
            new RequiredSkillRequest(Guid.NewGuid()));

        Assert.IsNull(skills);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
        _tournamentRepository.Verify(r => r.UpdateAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnForbiddenAndNotPersist_When_ActorIsNotTheTournamentOrganizer()
    {
        var organizer = CreateUser("ana@mail.com", "anag", Role.Organizer);
        var otherOrganizer = CreateUser("otro@mail.com", "otrog", Role.Organizer);
        var tournament = CreateTournament(organizer);
        var skill = CreateSkill();
        GivenTournamentAndSkill(tournament, skill);
        var service = CreateService();

        var (skills, notification) = await service.AddRequiredSkill(otherOrganizer.Id, tournament.Id,
            new RequiredSkillRequest(skill.Id));

        Assert.IsNull(skills);
        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors[0].Kind);
        Assert.IsEmpty(tournament.RequiredSkills);
        _tournamentRepository.Verify(r => r.UpdateAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnValidationError_When_SkillIdIsEmpty()
    {
        var organizer = CreateUser("ana@mail.com", "anag", Role.Organizer);
        var tournament = CreateTournament(organizer);
        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        var service = CreateService();

        var (skills, notification) = await service.AddRequiredSkill(organizer.Id, tournament.Id,
            new RequiredSkillRequest(Guid.Empty));

        Assert.IsNull(skills);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors[0].Kind);
        _tournamentRepository.Verify(r => r.UpdateAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnNotFoundAndNotPersist_When_SkillDoesNotExist()
    {
        var organizer = CreateUser("ana@mail.com", "anag", Role.Organizer);
        var tournament = CreateTournament(organizer);
        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        var service = CreateService();

        var (skills, notification) = await service.AddRequiredSkill(organizer.Id, tournament.Id,
            new RequiredSkillRequest(Guid.NewGuid()));

        Assert.IsNull(skills);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
        _tournamentRepository.Verify(r => r.UpdateAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnDomainErrorsAndNotPersist_When_SkillIsInactive()
    {
        var organizer = CreateUser("ana@mail.com", "anag", Role.Organizer);
        var tournament = CreateTournament(organizer);
        var skill = CreateSkill();
        skill.Deactivate();
        GivenTournamentAndSkill(tournament, skill);
        var service = CreateService();

        var (skills, notification) = await service.AddRequiredSkill(organizer.Id, tournament.Id,
            new RequiredSkillRequest(skill.Id));

        Assert.IsNull(skills);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        _tournamentRepository.Verify(r => r.UpdateAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnOneConflictPerPlayerAndNotPersist_When_AcceptedPlayersLackTheSkill()
    {
        var organizer = CreateUser("ana@mail.com", "anag", Role.Organizer);
        var player = CreateUser("bruno@mail.com", "brunop", Role.Player);
        var tournament = CreateTournament(organizer);
        var skill = CreateSkill();
        GivenTournamentAndSkill(tournament, skill, [player]);
        var service = CreateService();

        var (skills, notification) = await service.AddRequiredSkill(organizer.Id, tournament.Id,
            new RequiredSkillRequest(skill.Id));

        Assert.IsNull(skills);
        CollectionAssert.AreEqual(new[] { "Player 'brunop' does not have the skill declared." },
            notification.Errors.Select(error => error.Message).ToArray());
        _tournamentRepository.Verify(r => r.UpdateAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_RemoveRequiredSkillAndPersist_When_OrganizerOwnsOpenTournament()
    {
        var organizer = CreateUser("ana@mail.com", "anag", Role.Organizer);
        var tournament = CreateTournament(organizer);
        var skill = CreateSkill();
        tournament.AddRequiredSkill(skill, []);
        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        var service = CreateService();

        var notification = await service.RemoveRequiredSkill(organizer.Id, tournament.Id, skill.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsEmpty(tournament.RequiredSkills);
        _tournamentRepository.Verify(r => r.UpdateAsync(tournament), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnNotFoundAndNotPersist_When_TournamentDoesNotExistOnRemove()
    {
        var service = CreateService();

        var notification = await service.RemoveRequiredSkill(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
        _tournamentRepository.Verify(r => r.UpdateAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnForbiddenAndNotPersist_When_ActorIsNotTheOrganizerOnRemove()
    {
        var organizer = CreateUser("ana@mail.com", "anag", Role.Organizer);
        var tournament = CreateTournament(organizer);
        var skill = CreateSkill();
        tournament.AddRequiredSkill(skill, []);
        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        var service = CreateService();

        var notification = await service.RemoveRequiredSkill(Guid.NewGuid(), tournament.Id, skill.Id);

        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors[0].Kind);
        Assert.HasCount(1, tournament.RequiredSkills);
        _tournamentRepository.Verify(r => r.UpdateAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnDomainErrorAndNotPersist_When_SkillIsNotRequiredOnRemove()
    {
        var organizer = CreateUser("ana@mail.com", "anag", Role.Organizer);
        var tournament = CreateTournament(organizer);
        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        var service = CreateService();

        var notification = await service.RemoveRequiredSkill(organizer.Id, tournament.Id, Guid.NewGuid());

        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
        _tournamentRepository.Verify(r => r.UpdateAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnRequiredSkills_When_TournamentIsVisible()
    {
        var organizer = CreateUser("ana@mail.com", "anag", Role.Organizer);
        var tournament = CreateTournament(organizer);
        var skill = CreateSkill();
        tournament.AddRequiredSkill(skill, []);
        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        var service = CreateService();

        var (skills, notification) = await service.GetRequiredSkills(tournament.Id, isAuthenticated: false);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(skills);
        CollectionAssert.AreEqual(new[] { skill }, skills.ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnNotFound_When_TournamentDoesNotExistOnGetRequiredSkills()
    {
        var service = CreateService();

        var (skills, notification) = await service.GetRequiredSkills(Guid.NewGuid(), isAuthenticated: false);

        Assert.IsNull(skills);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, true)]
    public async Task Should_HideCancelledTournamentRequiredSkills_Only_When_CallerIsAnonymous(bool isAuthenticated,
        bool expectedVisible)
    {
        var organizer = CreateUser("ana@mail.com", "anag", Role.Organizer);
        var tournament = CreateTournament(organizer);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, TournamentStatus.Cancelled);
        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        var service = CreateService();

        var (skills, notification) = await service.GetRequiredSkills(tournament.Id, isAuthenticated);

        Assert.AreEqual(expectedVisible, skills is not null);
        Assert.AreEqual(!expectedVisible, notification.HasErrors);
    }
}
