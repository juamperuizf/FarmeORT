using BusinessLogic;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IDataAccess;
using Models;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class PlayerSkillServiceTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<ISkillRepository> _skillRepository = new();
    private readonly Mock<IPlayerSkillRepository> _playerSkillRepository = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();

    private static User CreatePlayer()
    {
        var (player, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashed-value", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(player);
        return player;
    }

    private static Skill CreateSkill()
    {
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        return skill;
    }

    private PlayerSkillService CreateService()
    {
        return new PlayerSkillService(_userRepository.Object, _skillRepository.Object, _playerSkillRepository.Object,
            _enrollmentRepository.Object);
    }

    [TestMethod]
    public void Should_PersistDeclaration_When_PlayerAndActiveSkillExist()
    {
        var player = CreatePlayer();
        var skill = CreateSkill();
        _userRepository.Setup(r => r.GetById(player.Id)).Returns(player);
        _skillRepository.Setup(r => r.GetById(skill.Id)).Returns(skill);
        var service = CreateService();

        var (declaration, notification) = service.DeclareSkill(player.Id, new PlayerSkillRequest(skill.Id, 4));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(declaration);
        Assert.AreEqual(player.Id, declaration.Player.Id);
        Assert.AreEqual(skill.Id, declaration.Skill.Id);
        Assert.AreEqual(4, declaration.MasteryLevel);
        Assert.AreNotEqual(default, declaration.DeclaredAt);
        _playerSkillRepository.Verify(r => r.Add(declaration), Times.Once);
    }

    [TestMethod]
    public void Should_RejectMasteryLevelOutsideRange_When_DeclaringSkill()
    {
        var player = CreatePlayer();
        var skill = CreateSkill();
        _userRepository.Setup(r => r.GetById(player.Id)).Returns(player);
        _skillRepository.Setup(r => r.GetById(skill.Id)).Returns(skill);
        var service = CreateService();

        var (declaration, notification) = service.DeclareSkill(player.Id, new PlayerSkillRequest(skill.Id, 0));

        Assert.IsNull(declaration);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors[0].Kind);
        _playerSkillRepository.Verify(r => r.Exists(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        _playerSkillRepository.Verify(r => r.Add(It.IsAny<PlayerSkill>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnConflictAndNotSave_When_SkillAlreadyDeclared()
    {
        var player = CreatePlayer();
        var skill = CreateSkill();
        _userRepository.Setup(r => r.GetById(player.Id)).Returns(player);
        _skillRepository.Setup(r => r.GetById(skill.Id)).Returns(skill);
        _playerSkillRepository.Setup(r => r.Exists(player.Id, skill.Id)).Returns(true);
        var service = CreateService();

        var (declaration, notification) = service.DeclareSkill(player.Id, new PlayerSkillRequest(skill.Id, 4));

        Assert.IsNull(declaration);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        _playerSkillRepository.Verify(r => r.Add(It.IsAny<PlayerSkill>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnNotFoundAndNotSave_When_SkillDoesNotExist()
    {
        var player = CreatePlayer();
        _userRepository.Setup(r => r.GetById(player.Id)).Returns(player);
        var service = CreateService();

        var (declaration, notification) = service.DeclareSkill(player.Id,
            new PlayerSkillRequest(Guid.NewGuid(), 4));

        Assert.IsNull(declaration);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
        _playerSkillRepository.Verify(r => r.Add(It.IsAny<PlayerSkill>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnConflictAndNotSave_When_SkillIsInactive()
    {
        var player = CreatePlayer();
        var skill = CreateSkill();
        skill.Deactivate();
        _userRepository.Setup(r => r.GetById(player.Id)).Returns(player);
        _skillRepository.Setup(r => r.GetById(skill.Id)).Returns(skill);
        var service = CreateService();

        var (declaration, notification) = service.DeclareSkill(player.Id,
            new PlayerSkillRequest(skill.Id, 4));

        Assert.IsNull(declaration);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        _playerSkillRepository.Verify(r => r.Add(It.IsAny<PlayerSkill>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnNotFoundAndNotSave_When_PlayerDoesNotExist()
    {
        var service = CreateService();

        var (declaration, notification) = service.DeclareSkill(Guid.NewGuid(),
            new PlayerSkillRequest(Guid.NewGuid(), 4));

        Assert.IsNull(declaration);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
        _skillRepository.Verify(r => r.GetById(It.IsAny<Guid>()), Times.Never);
        _playerSkillRepository.Verify(r => r.Add(It.IsAny<PlayerSkill>()), Times.Never);
    }

    [TestMethod]
    public void Should_RemoveDeclaration_When_PlayerHasDeclaredTheSkill()
    {
        var player = CreatePlayer();
        var skill = CreateSkill();
        var (declaration, _) = PlayerSkill.Create(player, skill, 4, new DateOnly(2026, 9, 29));
        Assert.IsNotNull(declaration);
        _playerSkillRepository.Setup(r => r.GetByPlayerAndSkill(player.Id, skill.Id)).Returns(declaration);
        _enrollmentRepository.Setup(r => r.GetByPlayerId(player.Id)).Returns([]);
        var service = CreateService();

        var notification = service.RemoveSkill(player.Id, skill.Id);

        Assert.IsFalse(notification.HasErrors);
        _enrollmentRepository.Verify(r => r.GetByPlayerId(player.Id), Times.Once);
        _playerSkillRepository.Verify(r => r.Remove(declaration), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnNotFoundAndNotRemove_When_PlayerHasNotDeclaredTheSkill()
    {
        var playerId = Guid.NewGuid();
        var skillId = Guid.NewGuid();
        var service = CreateService();

        var notification = service.RemoveSkill(playerId, skillId);

        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        _playerSkillRepository.Verify(r => r.GetByPlayerAndSkill(playerId, skillId), Times.Once);
        _enrollmentRepository.Verify(r => r.GetByPlayerId(It.IsAny<Guid>()), Times.Never);
        _playerSkillRepository.Verify(r => r.Remove(It.IsAny<PlayerSkill>()), Times.Never);
    }

    private static Enrollment CreateEnrollment(User player, Skill skill)
    {
        var (organizer, _) = User.Create("Ana", "Gomez", "org@mail.com", "organizer",
            "hashed-value", new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(organizer);
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Sample tournament description",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, organizer);
        Assert.IsNotNull(tournament);
        Assert.IsFalse(tournament.AddRequiredSkill(skill, []).HasErrors);
        var (enrollment, _) = Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, [skill]);
        Assert.IsNotNull(enrollment);
        return enrollment;
    }

    [TestMethod]
    [DataRow(TournamentStatus.Open)]
    [DataRow(TournamentStatus.InProgress)]
    public void Should_ReturnConflictAndNotRemove_When_AcceptedEnrollmentRequiresSkill(TournamentStatus status)
    {
        var player = CreatePlayer();
        var skill = CreateSkill();
        var (declaration, _) = PlayerSkill.Create(player, skill, 4, new DateOnly(2026, 9, 29));
        Assert.IsNotNull(declaration);
        var enrollment = CreateEnrollment(player, skill);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(enrollment.Tournament, status);
        _playerSkillRepository.Setup(r => r.GetByPlayerAndSkill(player.Id, skill.Id)).Returns(declaration);
        _enrollmentRepository.Setup(r => r.GetByPlayerId(player.Id)).Returns([enrollment]);
        var service = CreateService();

        var notification = service.RemoveSkill(player.Id, skill.Id);

        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        _playerSkillRepository.Verify(r => r.Remove(It.IsAny<PlayerSkill>()), Times.Never);
    }
}
