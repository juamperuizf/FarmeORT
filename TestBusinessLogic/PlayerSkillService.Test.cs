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
        return new PlayerSkillService(_userRepository.Object, _skillRepository.Object, _playerSkillRepository.Object);
    }

    [TestMethod]
    public async Task Should_PersistDeclaration_When_PlayerAndActiveSkillExist()
    {
        var player = CreatePlayer();
        var skill = CreateSkill();
        _userRepository.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);
        _skillRepository.Setup(r => r.GetByIdAsync(skill.Id)).ReturnsAsync(skill);
        var service = CreateService();

        var (declaration, notification) = await service.DeclareSkill(player.Id, new PlayerSkillRequest(skill.Id, 4));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(declaration);
        Assert.AreEqual(player.Id, declaration.Player.Id);
        Assert.AreEqual(skill.Id, declaration.Skill.Id);
        Assert.AreEqual(4, declaration.MasteryLevel);
        Assert.AreNotEqual(default, declaration.DeclaredAt);
        _playerSkillRepository.Verify(r => r.AddAsync(declaration), Times.Once);
    }

    [TestMethod]
    public async Task Should_RejectMasteryLevelOutsideRange_When_DeclaringSkill()
    {
        var player = CreatePlayer();
        var skill = CreateSkill();
        _userRepository.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);
        _skillRepository.Setup(r => r.GetByIdAsync(skill.Id)).ReturnsAsync(skill);
        var service = CreateService();

        var (declaration, notification) = await service.DeclareSkill(player.Id, new PlayerSkillRequest(skill.Id, 0));

        Assert.IsNull(declaration);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors[0].Kind);
        _playerSkillRepository.Verify(r => r.ExistsAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        _playerSkillRepository.Verify(r => r.AddAsync(It.IsAny<PlayerSkill>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnConflictAndNotSave_When_SkillAlreadyDeclared()
    {
        var player = CreatePlayer();
        var skill = CreateSkill();
        _userRepository.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);
        _skillRepository.Setup(r => r.GetByIdAsync(skill.Id)).ReturnsAsync(skill);
        _playerSkillRepository.Setup(r => r.ExistsAsync(player.Id, skill.Id)).ReturnsAsync(true);
        var service = CreateService();

        var (declaration, notification) = await service.DeclareSkill(player.Id, new PlayerSkillRequest(skill.Id, 4));

        Assert.IsNull(declaration);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        _playerSkillRepository.Verify(r => r.AddAsync(It.IsAny<PlayerSkill>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnNotFoundAndNotSave_When_SkillDoesNotExist()
    {
        var player = CreatePlayer();
        _userRepository.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);
        var service = CreateService();

        var (declaration, notification) = await service.DeclareSkill(player.Id,
            new PlayerSkillRequest(Guid.NewGuid(), 4));

        Assert.IsNull(declaration);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
        _playerSkillRepository.Verify(r => r.AddAsync(It.IsAny<PlayerSkill>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnConflictAndNotSave_When_SkillIsInactive()
    {
        var player = CreatePlayer();
        var skill = CreateSkill();
        skill.Deactivate();
        _userRepository.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);
        _skillRepository.Setup(r => r.GetByIdAsync(skill.Id)).ReturnsAsync(skill);
        var service = CreateService();

        var (declaration, notification) = await service.DeclareSkill(player.Id,
            new PlayerSkillRequest(skill.Id, 4));

        Assert.IsNull(declaration);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        _playerSkillRepository.Verify(r => r.AddAsync(It.IsAny<PlayerSkill>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnNotFoundAndNotSave_When_PlayerDoesNotExist()
    {
        var service = CreateService();

        var (declaration, notification) = await service.DeclareSkill(Guid.NewGuid(),
            new PlayerSkillRequest(Guid.NewGuid(), 4));

        Assert.IsNull(declaration);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
        _skillRepository.Verify(r => r.GetByIdAsync(It.IsAny<Guid>()), Times.Never);
        _playerSkillRepository.Verify(r => r.AddAsync(It.IsAny<PlayerSkill>()), Times.Never);
    }
}
