using Domain.Battles;
using Domain.Entities;
using Domain.Enums;
using Domain.Matchmaking;
using Moq;

namespace TestDomain;

[TestClass]
public class BattleTests
{
    [TestMethod]
    public void Should_RecordLaunchAndSwitchTurn_When_CurrentPlayerUsesDeclaredSkill()
    {
        var battle = CreateBattle();
        var player = battle.CurrentPlayer!;
        var skill = CreateSkill("SKILL1");
        var declaration = PlayerSkill.Create(player, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill!;
        var launchedAt = new DateTime(2026, 10, 2, 18, 0, 0, DateTimeKind.Utc);

        var (launch, notification) = battle.LaunchSkill(player.Id, skill, declaration, launchedAt);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(launch);
        Assert.AreNotEqual(Guid.Empty, launch.Id);
        Assert.AreSame(battle, launch.Battle);
        Assert.AreEqual(1, launch.TurnNumber);
        Assert.AreSame(player, launch.Player);
        Assert.AreSame(skill, launch.Skill);
        Assert.AreEqual(launchedAt, launch.LaunchedAt);
        Assert.AreSame(launch, battle.Launches.Single());
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        Assert.AreSame(battle.PlayerA.Id == player.Id ? battle.PlayerB : battle.PlayerA, battle.CurrentPlayer);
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

    private static Skill CreateSkill(string code)
    {
        var skill = Skill.Create(code, $"Skill {code}", "Skill description longer than twenty characters",
            "Meme", 3).Skill;
        Assert.IsNotNull(skill);
        return skill;
    }
}
