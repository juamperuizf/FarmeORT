using BusinessLogic;
using Domain.Battles;
using Domain.Entities;
using Domain.Enums;
using Domain.Matchmaking;
using Domain.Shared.Validation;
using IDataAccess;
using Models;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class BattleServiceTests
{
    private readonly Mock<IBattleRepository> _battles = new();
    private readonly Mock<ISkillRepository> _skills = new();
    private readonly Mock<IPlayerSkillRepository> _declaredSkills = new();

    [TestMethod]
    public void Should_SaveLaunchAndReturnNextTurn_When_PlayerUsesDeclaredSkill()
    {
        var battle = CreateBattle();
        var player = battle.CurrentPlayer!;
        var skill = CreateSkill();
        var declaration = PlayerSkill.Create(player, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill!;
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);
        _skills.Setup(repository => repository.GetById(skill.Id)).Returns(skill);
        _declaredSkills.Setup(repository => repository.GetByPlayerAndSkill(player.Id, skill.Id)).Returns(declaration);

        var (response, notification) = CreateService().LaunchSkill(player.Id, battle.Id,
            new LaunchSkillRequest(skill.Id));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(response);
        Assert.AreEqual(1, response.TurnNumber);
        Assert.AreEqual("Pending", response.BattleStatus);
        Assert.AreEqual(battle.PlayerA.Id == player.Id ? battle.PlayerB.Nickname : battle.PlayerA.Nickname,
            response.NextPlayerNickname);
        _battles.Verify(repository => repository.AddLaunch(It.Is<SkillLaunch>(launch =>
            launch.TurnNumber == 1 && launch.Player.Id == player.Id && launch.Skill.Id == skill.Id)), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnForbidden_When_OrganizerDoesNotOwnBattle()
    {
        var battle = CreateBattle();
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);

        var (response, notification) = CreateService().ResolveBattle(Guid.NewGuid(), battle.Id,
            new ResolveBattleRequest(battle.PlayerA.Id, "The opponent did not appear for the battle."));

        Assert.IsNull(response);
        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors.Single().Kind);
        _battles.Verify(repository => repository.GetById(battle.Id), Times.Once);
        _battles.VerifyNoOtherCalls();
    }

    private BattleService CreateService()
    {
        return new BattleService(_battles.Object, _skills.Object, _declaredSkills.Object);
    }

    private static Battle CreateBattle()
    {
        var organizer = CreateUser("organizer", Role.Organizer);
        var tournament = Tournament.Create("TORNEO1", "Copa FarmeORT", "Tournament description for a battle",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(14), 4, organizer).Tournament!;
        var players = Enumerable.Range(1, 4).Select(number => CreateUser($"player{number}", Role.Player)).ToList();
        var selector = new Mock<IRandomPlayerSelector>();
        selector.Setup(random => random.Select(It.IsAny<User>(), It.IsAny<User>()))
            .Returns((User first, User _) => first);
        var round = tournament.GenerateRound(players, new EloDescendingPairing(), selector.Object).Round!;
        return round.Battles[0];
    }

    private static User CreateUser(string nickname, Role role)
    {
        var user = User.Create("Ana", "Gomez", $"{nickname}@mail.com", nickname,
            "hashed-value", new DateOnly(1990, 1, 1), role).User;
        Assert.IsNotNull(user);
        return user;
    }

    private static Skill CreateSkill()
    {
        var skill = Skill.Create("SKILL1", "Skill Uno", "Skill description longer than twenty characters",
            "Meme", 3).Skill;
        Assert.IsNotNull(skill);
        return skill;
    }
}
