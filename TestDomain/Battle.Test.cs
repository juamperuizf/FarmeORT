using Domain.Battles;
using Domain.Entities;
using Domain.Enums;
using Domain.Matchmaking;
using Domain.Shared.Validation;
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

    [TestMethod]
    public void Should_EnterArbitrationAndClearCurrentPlayer_When_EighthSkillIsLaunched()
    {
        var battle = CreateBattle();
        var skills = Enumerable.Range(1, 4).Select(number => CreateSkill($"SKILL{number}")).ToList();
        var launches = new List<SkillLaunch>();
        for(var turn = 1; turn <= 8; turn++)
        {
            var player = battle.CurrentPlayer!;
            var skill = skills[(turn - 1) / 2];
            var declaration = PlayerSkill.Create(player, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill!;
            var (launch, notification) = battle.LaunchSkill(player.Id, skill, declaration, DateTime.UtcNow);
            Assert.IsFalse(notification.HasErrors);
            Assert.IsNotNull(launch);
            launches.Add(launch);
        }

        Assert.AreEqual(BattleStatus.Arbitration, battle.Status);
        Assert.IsNull(battle.CurrentPlayer);
        Assert.HasCount(8, battle.Launches);
        CollectionAssert.AreEqual(Enumerable.Range(1, 8).ToArray(), launches.Select(launch => launch.TurnNumber).ToArray());
        Assert.AreEqual(4, launches.Count(launch => launch.Player.Id == battle.PlayerA.Id));
        Assert.AreEqual(4, launches.Count(launch => launch.Player.Id == battle.PlayerB.Id));

        var (rejected, error) = battle.LaunchSkill(battle.PlayerA.Id, skills[0],
            PlayerSkill.Create(battle.PlayerA, skills[0], 2, new DateOnly(2026, 10, 2)).PlayerSkill,
            DateTime.UtcNow);
        Assert.IsNull(rejected);
        Assert.AreEqual(NotificationErrorKind.Conflict, error.Errors.Single().Kind);
        Assert.HasCount(8, battle.Launches);
    }

    [TestMethod]
    public void Should_RejectRepeatedSkillOnlyForSamePlayer()
    {
        var battle = CreateBattle();
        var firstPlayer = battle.CurrentPlayer!;
        var skill = CreateSkill("SKILL1");
        var firstDeclaration = PlayerSkill.Create(firstPlayer, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill;
        var first = battle.LaunchSkill(firstPlayer.Id, skill, firstDeclaration, DateTime.UtcNow);
        Assert.IsFalse(first.Notification.HasErrors);
        var secondPlayer = battle.CurrentPlayer!;
        var secondDeclaration = PlayerSkill.Create(secondPlayer, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill;
        var second = battle.LaunchSkill(secondPlayer.Id, skill, secondDeclaration, DateTime.UtcNow);
        Assert.IsFalse(second.Notification.HasErrors);

        var (repeated, notification) = battle.LaunchSkill(firstPlayer.Id, skill, firstDeclaration, DateTime.UtcNow);

        Assert.IsNull(repeated);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.HasCount(2, battle.Launches);
        Assert.AreSame(firstPlayer, battle.CurrentPlayer);
    }

    [TestMethod]
    public void Should_RequireRemainingMandatorySkills_When_TwoTurnsRemain()
    {
        var mandatoryA = CreateSkill("MANDATORY1");
        var mandatoryB = CreateSkill("MANDATORY2");
        var battle = CreateBattle(mandatoryA, mandatoryB);
        var firstPlayer = battle.CurrentPlayer!;
        var freeSkills = Enumerable.Range(1, 3).Select(number => CreateSkill($"FREESKILL{number}")).ToList();

        foreach(var skill in freeSkills.Take(2))
        {
            var firstDeclaration = PlayerSkill.Create(firstPlayer, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill;
            var first = battle.LaunchSkill(firstPlayer.Id, skill, firstDeclaration, DateTime.UtcNow);
            Assert.IsFalse(first.Notification.HasErrors);
            var otherPlayer = battle.CurrentPlayer!;
            var otherDeclaration = PlayerSkill.Create(otherPlayer, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill;
            var second = battle.LaunchSkill(otherPlayer.Id, skill, otherDeclaration, DateTime.UtcNow);
            Assert.IsFalse(second.Notification.HasErrors);
        }

        var freeDeclaration = PlayerSkill.Create(firstPlayer, freeSkills[2], 2, new DateOnly(2026, 10, 2)).PlayerSkill;
        var (rejected, notification) = battle.LaunchSkill(firstPlayer.Id, freeSkills[2], freeDeclaration, DateTime.UtcNow);

        Assert.IsNull(rejected);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.HasCount(4, battle.Launches);
        Assert.AreSame(firstPlayer, battle.CurrentPlayer);

        var mandatoryDeclaration = PlayerSkill.Create(firstPlayer, mandatoryA, 2, new DateOnly(2026, 10, 2)).PlayerSkill;
        var accepted = battle.LaunchSkill(firstPlayer.Id, mandatoryA, mandatoryDeclaration, DateTime.UtcNow);
        Assert.IsFalse(accepted.Notification.HasErrors);
        Assert.IsNotNull(accepted.Launch);
    }

    [TestMethod]
    public void Should_RejectLaunchAsForbidden_When_ActorIsNotBattleParticipant()
    {
        var battle = CreateBattle();
        var outsider = CreateUser("outsider", Role.Player);
        var skill = CreateSkill("SKILL1");
        var declaration = PlayerSkill.Create(outsider, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill!;

        var (launch, notification) = battle.LaunchSkill(outsider.Id, skill, declaration, DateTime.UtcNow);

        Assert.IsNull(launch);
        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors.Single().Kind);
        Assert.IsEmpty(battle.Launches);
    }

    [TestMethod]
    public void Should_RejectLaunchAsConflict_When_ItIsNotActorsTurn()
    {
        var battle = CreateBattle();
        var startingPlayer = battle.CurrentPlayer!;
        var waitingPlayer = startingPlayer.Id == battle.PlayerA.Id ? battle.PlayerB : battle.PlayerA;
        var skill = CreateSkill("SKILL1");
        var declaration = PlayerSkill.Create(waitingPlayer, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill!;

        var (launch, notification) = battle.LaunchSkill(waitingPlayer.Id, skill, declaration, DateTime.UtcNow);

        Assert.IsNull(launch);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.IsEmpty(battle.Launches);
        Assert.AreSame(startingPlayer, battle.CurrentPlayer);
    }

    [TestMethod]
    public void Should_RejectLaunchAsConflict_When_SkillIsNotDeclaredByActor()
    {
        var battle = CreateBattle();
        var player = battle.CurrentPlayer!;
        var opponent = player.Id == battle.PlayerA.Id ? battle.PlayerB : battle.PlayerA;
        var skill = CreateSkill("SKILL1");
        var otherSkill = CreateSkill("SKILL2");
        var declarations = new PlayerSkill?[]
        {
            null,
            PlayerSkill.Create(player, otherSkill, 2, new DateOnly(2026, 10, 2)).PlayerSkill,
            PlayerSkill.Create(opponent, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill,
        };

        foreach(var declaration in declarations)
        {
            var (launch, notification) = battle.LaunchSkill(player.Id, skill, declaration, DateTime.UtcNow);

            Assert.IsNull(launch);
            Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        }

        Assert.IsEmpty(battle.Launches);
        Assert.AreSame(player, battle.CurrentPlayer);
    }

    [TestMethod]
    public void Should_ClearCurrentPlayer_When_TournamentCancelsPendingBattle()
    {
        var battle = CreateBattle();

        var notification = battle.Round.Tournament.Cancel([]);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(BattleStatus.Cancelled, battle.Status);
        Assert.IsNull(battle.CurrentPlayer);
    }

    [TestMethod]
    public void Should_AllowPreviouslyDeclaredInactiveSkill_When_Launching()
    {
        var battle = CreateBattle();
        var player = battle.CurrentPlayer!;
        var skill = CreateSkill("SKILL1");
        var declaration = PlayerSkill.Create(player, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill!;
        skill.Deactivate();

        var (launch, notification) = battle.LaunchSkill(player.Id, skill, declaration, DateTime.UtcNow);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(launch);
        Assert.HasCount(1, battle.Launches);
    }

    [TestMethod]
    public void Should_FinishPendingBattle_When_WinnerIsParticipant()
    {
        var battle = CreateBattle();

        var notification = battle.Resolve(battle.PlayerA.Id, "The opponent did not appear for the battle.", 0, 0);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(BattleStatus.Finished, battle.Status);
        Assert.AreSame(battle.PlayerA, battle.Winner);
        Assert.IsNull(battle.CurrentPlayer);
        Assert.AreEqual(1200, battle.PlayerA.Elo);
        Assert.AreEqual(1200, battle.PlayerB.Elo);
    }

    [TestMethod]
    public void Should_KeepResolutionCommentAndEloChanges_InBattleHistory()
    {
        var battle = CreateBattle();
        Assert.IsNull(battle.Comment);
        Assert.IsNull(battle.EloChangePlayerA);
        Assert.IsNull(battle.EloChangePlayerB);

        var notification = battle.Resolve(battle.PlayerA.Id,
            "  The opponent did not appear for the battle.  ", 16, -16);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual("The opponent did not appear for the battle.", battle.Comment);
        Assert.AreEqual(16, battle.EloChangePlayerA);
        Assert.AreEqual(-16, battle.EloChangePlayerB);
    }

    [TestMethod]
    public void Should_FinishArbitrationBattle_When_OrganizerChoosesWinner()
    {
        var battle = CreateBattle();
        var skills = Enumerable.Range(1, 4).Select(number => CreateSkill($"SKILL{number}")).ToList();
        for(var turn = 1; turn <= 8; turn++)
        {
            var player = battle.CurrentPlayer!;
            var skill = skills[(turn - 1) / 2];
            var declaration = PlayerSkill.Create(player, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill!;
            Assert.IsFalse(battle.LaunchSkill(player.Id, skill, declaration, DateTime.UtcNow)
                .Notification.HasErrors);
        }

        var notification = battle.Resolve(battle.PlayerB.Id, "Player B won after arbitration.", 0, 0);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(BattleStatus.Finished, battle.Status);
        Assert.AreSame(battle.PlayerB, battle.Winner);
        Assert.IsNull(battle.CurrentPlayer);
    }

    [TestMethod]
    public void Should_RejectInvalidResolutionWithoutChangingBattle()
    {
        var battle = CreateBattle();
        var currentPlayer = battle.CurrentPlayer;

        var invalidWinner = battle.Resolve(Guid.NewGuid(), "The opponent did not appear for the battle.", 0, 0);
        var shortComment = battle.Resolve(battle.PlayerA.Id, "Too short", 0, 0);
        var longComment = battle.Resolve(battle.PlayerA.Id, new string('a', 501), 0, 0);
        var blankComment = battle.Resolve(battle.PlayerA.Id, "          ", 0, 0);

        Assert.AreEqual(NotificationErrorKind.Validation, invalidWinner.Errors.Single().Kind);
        Assert.AreEqual(NotificationErrorKind.Validation, shortComment.Errors.Single().Kind);
        Assert.AreEqual(NotificationErrorKind.Validation, longComment.Errors.Single().Kind);
        Assert.AreEqual(NotificationErrorKind.Validation, blankComment.Errors.Single().Kind);
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        Assert.IsNull(battle.Winner);
        Assert.AreSame(currentPlayer, battle.CurrentPlayer);
    }

    [TestMethod]
    public void Should_RejectResolution_When_BattleIsCancelledOrFinished()
    {
        var cancelled = CreateBattle();
        cancelled.Round.Tournament.Cancel([]);
        var finished = CreateBattle();
        finished.Resolve(finished.PlayerA.Id, "The opponent did not appear for the battle.", 0, 0);

        var cancelledResult = cancelled.Resolve(cancelled.PlayerA.Id,
            "The opponent did not appear for the battle.", 0, 0);
        var finishedResult = finished.Resolve(finished.PlayerB.Id,
            "The opponent did not appear for the battle.", 0, 0);

        Assert.AreEqual(NotificationErrorKind.Conflict, cancelledResult.Errors.Single().Kind);
        Assert.AreEqual(NotificationErrorKind.Conflict, finishedResult.Errors.Single().Kind);
        Assert.AreEqual(BattleStatus.Cancelled, cancelled.Status);
        Assert.IsNull(cancelled.Winner);
        Assert.AreEqual(BattleStatus.Finished, finished.Status);
        Assert.AreSame(finished.PlayerA, finished.Winner);
    }

    [TestMethod]
    [DataRow(BattleStatus.Pending)]
    [DataRow(BattleStatus.Arbitration)]
    public void Should_ReportActiveCommitment_When_BattleIsUnresolved(BattleStatus status)
    {
        var battle = CreateBattle();
        typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, status);

        var notification = battle.ValidateActiveCommitment();

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(status, battle.Status);
    }

    [TestMethod]
    [DataRow(BattleStatus.Finished)]
    [DataRow(BattleStatus.Cancelled)]
    public void Should_ReportNoCommitment_When_BattleIsResolvedOrCancelled(BattleStatus status)
    {
        var battle = CreateBattle();
        typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, status);

        var notification = battle.ValidateActiveCommitment();

        Assert.IsFalse(notification.HasErrors);
    }

    private static Battle CreateBattle(params Skill[] requiredSkills)
    {
        var organizer = CreateUser("organizer", Role.Organizer);
        var tournament = Tournament.Create("TORNEO1", "Copa FarmeORT", "Tournament description for a battle",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(14), 4, organizer, EloRule.StandardId).Tournament!;
        foreach(var skill in requiredSkills)
        {
            Assert.IsFalse(tournament.AddRequiredSkill(skill, []).HasErrors);
        }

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

    [TestMethod]
    public void Should_RejectLaunchAndKeepTurn_When_TournamentIsSuspended()
    {
        var battle = CreateBattle();
        var player = battle.CurrentPlayer!;
        var skill = CreateSkill("SKILL1");
        var declaration = PlayerSkill.Create(player, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill!;
        Assert.IsFalse(battle.Round.Tournament.Suspend("Corte de luz en el estadio").HasErrors);

        var (launch, notification) = battle.LaunchSkill(player.Id, skill, declaration, DateTime.UtcNow);

        Assert.IsNull(launch);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual("Las batallas de un torneo suspendido no se pueden jugar.", notification.Errors.Single().Message);
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        Assert.AreSame(player, battle.CurrentPlayer);
        Assert.IsEmpty(battle.Launches);
    }

    [TestMethod]
    public void Should_RejectResolutionAndKeepBattle_When_TournamentIsSuspended()
    {
        var battle = CreateBattle();
        var currentPlayer = battle.CurrentPlayer;
        Assert.IsFalse(battle.Round.Tournament.Suspend("Corte de luz en el estadio").HasErrors);

        var notification = battle.Resolve(battle.PlayerA.Id, "Gano por mejor desempeno", 16, -16);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual("Las batallas de un torneo suspendido no se pueden jugar.", notification.Errors.Single().Message);
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        Assert.IsNull(battle.Winner);
        Assert.AreSame(currentPlayer, battle.CurrentPlayer);
    }
}
