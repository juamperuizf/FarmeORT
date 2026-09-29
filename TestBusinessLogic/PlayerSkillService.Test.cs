using BusinessLogic;
using Domain.Entities;
using Domain.Enums;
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
}
