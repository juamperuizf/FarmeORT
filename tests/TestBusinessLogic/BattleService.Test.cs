using BusinessLogic;
using Domain.Battles;
using Domain.Elo;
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
    private readonly Mock<IEnrollmentRepository> _enrollments = new();
    private readonly Mock<ITournamentRepository> _tournaments = new();
    private readonly Mock<IEloRuleRepository> _eloRules = new(MockBehavior.Strict);
    private readonly Mock<IEloCalculator> _eloCalculator = new();

    [TestMethod]
    public void Should_ResolveBattleAndEliminateLoser_When_OrganizerChoosesWinner()
    {
        var battle = CreateBattle();
        var loserEnrollment = battle.Round.Tournament.Enrollments.Single(enrollment =>
            enrollment.Player.Id == battle.PlayerB.Id);
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);
        _enrollments.Setup(repository => repository.GetAcceptedByTournamentId(battle.Round.Tournament.Id))
            .Returns([loserEnrollment]);
        SetupRule(battle, 32);
        _eloCalculator.Setup(calculator => calculator.Calculate(battle.PlayerA, battle.PlayerB, 32))
            .Returns((1216, 1184));

        var (response, notification) = CreateService().ResolveBattle(battle.Round.Tournament.Organizer.Id,
            battle.Id, new ResolveBattleRequest(battle.PlayerA.Id, "The opponent did not appear for the battle."));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(response);
        Assert.AreEqual("Finished", response.Status);
        Assert.AreEqual(battle.PlayerA.Nickname, response.WinnerNickname);
        Assert.AreEqual(16, response.EloChangePlayerA);
        Assert.AreEqual(-16, response.EloChangePlayerB);
        Assert.AreEqual(1216, response.NewEloPlayerA);
        Assert.AreEqual(1184, response.NewEloPlayerB);
        Assert.AreEqual(EnrollmentStatus.Eliminated, loserEnrollment.Status);
        _battles.Verify(repository => repository.SaveResolution(), Times.Once);
    }

    [TestMethod]
    public void Should_MapEloChangesToPlayerSlots_When_PlayerBWins()
    {
        var battle = CreateBattle();
        var loserEnrollment = battle.Round.Tournament.Enrollments.Single(enrollment =>
            enrollment.Player.Id == battle.PlayerA.Id);
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);
        _enrollments.Setup(repository => repository.GetAcceptedByTournamentId(battle.Round.Tournament.Id))
            .Returns([loserEnrollment]);
        SetupRule(battle, 32);
        _eloCalculator.Setup(calculator => calculator.Calculate(battle.PlayerB, battle.PlayerA, 32))
            .Returns((1216, 1184));

        var (response, notification) = CreateService().ResolveBattle(battle.Round.Tournament.Organizer.Id,
            battle.Id, new ResolveBattleRequest(battle.PlayerB.Id, "Player B won after arbitration."));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(response);
        Assert.AreEqual(battle.PlayerB.Nickname, response.WinnerNickname);
        Assert.AreEqual(-16, response.EloChangePlayerA);
        Assert.AreEqual(16, response.EloChangePlayerB);
        Assert.AreEqual(1184, response.NewEloPlayerA);
        Assert.AreEqual(1216, response.NewEloPlayerB);
        Assert.AreEqual(EnrollmentStatus.Eliminated, loserEnrollment.Status);
        _eloCalculator.VerifyAll();
        _battles.Verify(repository => repository.SaveResolution(), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnNotFoundWithoutSaving_When_ResolvedBattleDoesNotExist()
    {
        var battleId = Guid.NewGuid();
        _battles.Setup(repository => repository.GetById(battleId)).Returns((Battle?)null);

        var (response, notification) = CreateService().ResolveBattle(Guid.NewGuid(), battleId,
            new ResolveBattleRequest(Guid.NewGuid(), "The opponent did not appear for the battle."));

        Assert.IsNull(response);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        _battles.Verify(repository => repository.SaveResolution(), Times.Never);
        _eloCalculator.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Should_ReturnConflictWithoutSaving_When_LosingPlayerHasNoAcceptedEnrollment()
    {
        var battle = CreateBattle();
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);
        _enrollments.Setup(repository => repository.GetAcceptedByTournamentId(battle.Round.Tournament.Id))
            .Returns([]);

        var (response, notification) = CreateService().ResolveBattle(battle.Round.Tournament.Organizer.Id,
            battle.Id, new ResolveBattleRequest(battle.PlayerA.Id, "The opponent did not appear for the battle."));

        Assert.IsNull(response);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        Assert.AreEqual(1200, battle.PlayerA.Elo);
        Assert.AreEqual(1200, battle.PlayerB.Elo);
        _battles.Verify(repository => repository.SaveResolution(), Times.Never);
        _eloCalculator.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Should_ReturnConflictWithoutSaving_When_LoserEnrollmentCannotBeEliminated()
    {
        var battle = CreateBattle();
        var loserEnrollment = battle.Round.Tournament.Enrollments.Single(enrollment =>
            enrollment.Player.Id == battle.PlayerB.Id);
        Assert.IsFalse(loserEnrollment.Eliminate().HasErrors);
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);
        _enrollments.Setup(repository => repository.GetAcceptedByTournamentId(battle.Round.Tournament.Id))
            .Returns([loserEnrollment]);
        SetupRule(battle, 32);
        _eloCalculator.Setup(calculator => calculator.Calculate(battle.PlayerA, battle.PlayerB, 32))
            .Returns((1216, 1184));

        var (response, notification) = CreateService().ResolveBattle(battle.Round.Tournament.Organizer.Id,
            battle.Id, new ResolveBattleRequest(battle.PlayerA.Id, "The opponent did not appear for the battle."));

        Assert.IsNull(response);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        _battles.Verify(repository => repository.SaveResolution(), Times.Never);
    }

    [TestMethod]
    public void Should_RejectResolutionWithoutSaving_When_BattleIsAlreadyFinished()
    {
        var battle = CreateBattle();
        var organizerId = battle.Round.Tournament.Organizer.Id;
        Assert.IsFalse(battle.Resolve(battle.PlayerA.Id,
            "The opponent did not appear for the battle.", 0, 0).HasErrors);
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);

        var (response, notification) = CreateService().ResolveBattle(organizerId, battle.Id,
            new ResolveBattleRequest(battle.PlayerB.Id, "Trying to resolve the battle twice."));

        Assert.IsNull(response);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(1200, battle.PlayerA.Elo);
        Assert.AreEqual(1200, battle.PlayerB.Elo);
        _battles.Verify(repository => repository.SaveResolution(), Times.Never);
        _eloCalculator.VerifyNoOtherCalls();
    }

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
            launch.Id == response.Id && launch.TurnNumber == 1 && launch.Player.Id == player.Id
            && launch.Skill.Id == skill.Id)), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnNotFoundWithoutSaving_When_LaunchBattleDoesNotExist()
    {
        var battleId = Guid.NewGuid();
        _battles.Setup(repository => repository.GetById(battleId)).Returns((Battle?)null);

        var (response, notification) = CreateService().LaunchSkill(Guid.NewGuid(), battleId,
            new LaunchSkillRequest(Guid.NewGuid()));

        Assert.IsNull(response);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        _battles.Verify(repository => repository.AddLaunch(It.IsAny<SkillLaunch>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnValidationErrorWithoutSaving_When_LaunchSkillIdIsEmpty()
    {
        var battle = CreateBattle();
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);

        var (response, notification) = CreateService().LaunchSkill(battle.CurrentPlayer!.Id, battle.Id,
            new LaunchSkillRequest(Guid.Empty));

        Assert.IsNull(response);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors.Single().Kind);
        _skills.VerifyNoOtherCalls();
        _battles.Verify(repository => repository.AddLaunch(It.IsAny<SkillLaunch>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnNotFoundWithoutSaving_When_LaunchSkillDoesNotExist()
    {
        var battle = CreateBattle();
        var skillId = Guid.NewGuid();
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);
        _skills.Setup(repository => repository.GetById(skillId)).Returns((Skill?)null);

        var (response, notification) = CreateService().LaunchSkill(battle.CurrentPlayer!.Id, battle.Id,
            new LaunchSkillRequest(skillId));

        Assert.IsNull(response);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        _declaredSkills.VerifyNoOtherCalls();
        _battles.Verify(repository => repository.AddLaunch(It.IsAny<SkillLaunch>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnBattleRuleErrorWithoutSaving_When_PlayerLaunchesOutOfTurn()
    {
        var battle = CreateBattle();
        var waitingPlayer = battle.CurrentPlayer!.Id == battle.PlayerA.Id ? battle.PlayerB : battle.PlayerA;
        var skill = CreateSkill();
        var declaration = PlayerSkill.Create(waitingPlayer, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill!;
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);
        _skills.Setup(repository => repository.GetById(skill.Id)).Returns(skill);
        _declaredSkills.Setup(repository => repository.GetByPlayerAndSkill(waitingPlayer.Id, skill.Id))
            .Returns(declaration);

        var (response, notification) = CreateService().LaunchSkill(waitingPlayer.Id, battle.Id,
            new LaunchSkillRequest(skill.Id));

        Assert.IsNull(response);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.IsEmpty(battle.Launches);
        _battles.Verify(repository => repository.AddLaunch(It.IsAny<SkillLaunch>()), Times.Never);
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

    [TestMethod]
    public void Should_ReturnValidationError_When_BattlesQueryHasNoTournamentId()
    {
        var (battles, notification) = CreateService().GetBattles(Guid.NewGuid(), Role.Administrator,
            new GetBattlesQuery());

        Assert.IsNull(battles);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors.Single().Kind);
        _battles.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_BattlesTournamentDoesNotExist()
    {
        var tournamentId = Guid.NewGuid();
        _tournaments.Setup(repository => repository.GetById(tournamentId)).Returns((Tournament?)null);

        var (battles, notification) = CreateService().GetBattles(Guid.NewGuid(), Role.Administrator,
            new GetBattlesQuery(tournamentId));

        Assert.IsNull(battles);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        _battles.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Should_ReturnTournamentBattles_When_AdministratorConsults()
    {
        var battle = CreateBattle();
        var tournament = battle.Round.Tournament;
        Assert.IsFalse(battle.PlayerA.UpdateElo(1250).HasErrors);
        Assert.IsFalse(battle.PlayerB.UpdateElo(1180).HasErrors);
        _tournaments.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _battles.Setup(repository => repository.GetAll(It.Is<BattleFilter>(filter =>
                filter.TournamentId == tournament.Id && filter.Status == null && filter.Round == null
                && filter.PlayerId == null)))
            .Returns([battle]);

        var (battles, notification) = CreateService().GetBattles(Guid.NewGuid(), Role.Administrator,
            new GetBattlesQuery(tournament.Id));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(battles);
        var response = battles.Single();
        Assert.AreEqual(battle.Id, response.Id);
        Assert.AreEqual(1, response.Round);
        Assert.AreEqual(battle.PlayerA.Nickname, response.PlayerA.Nickname);
        Assert.AreEqual(1250, response.PlayerA.Elo);
        Assert.AreEqual(battle.PlayerB.Nickname, response.PlayerB.Nickname);
        Assert.AreEqual(1180, response.PlayerB.Elo);
        Assert.AreEqual("Pending", response.Status);
        Assert.AreEqual(battle.CurrentPlayer!.Nickname, response.CurrentPlayerNickname);
        Assert.IsNull(response.WinnerNickname);
    }

    [TestMethod]
    public void Should_ReturnForbidden_When_OrganizerDoesNotOwnBattlesTournament()
    {
        var tournament = CreateBattle().Round.Tournament;
        _tournaments.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);

        var (battles, notification) = CreateService().GetBattles(Guid.NewGuid(), Role.Organizer,
            new GetBattlesQuery(tournament.Id));

        Assert.IsNull(battles);
        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors.Single().Kind);
        _battles.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Should_ReturnTournamentBattles_When_OrganizerOwnsTournament()
    {
        var battle = CreateBattle();
        var tournament = battle.Round.Tournament;
        _tournaments.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _battles.Setup(repository => repository.GetAll(It.Is<BattleFilter>(filter =>
            filter.TournamentId == tournament.Id))).Returns([battle]);

        var (battles, notification) = CreateService().GetBattles(tournament.Organizer.Id, Role.Organizer,
            new GetBattlesQuery(tournament.Id));

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(battle.Id, battles!.Single().Id);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Should_ReturnForbidden_When_PlayerHasNoActiveEnrollmentInBattlesTournament(bool hasCancelledEnrollment)
    {
        var tournament = CreateBattle().Round.Tournament;
        var player = tournament.Enrollments[0].Player;
        var enrollments = new List<Enrollment>();
        if(hasCancelledEnrollment)
        {
            var cancelled = tournament.Enrollments[0];
            typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(cancelled, EnrollmentStatus.Cancelled);
            enrollments.Add(cancelled);
        }

        _tournaments.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _enrollments.Setup(repository => repository.GetAll(It.Is<EnrollmentFilter>(filter =>
            filter.PlayerId == player.Id && filter.TournamentId == tournament.Id))).Returns(enrollments);

        var (battles, notification) = CreateService().GetBattles(player.Id, Role.Player,
            new GetBattlesQuery(tournament.Id));

        Assert.IsNull(battles);
        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors.Single().Kind);
        _battles.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(EnrollmentStatus.Accepted)]
    [DataRow(EnrollmentStatus.Eliminated)]
    public void Should_ReturnTournamentBattles_When_PlayerIsAcceptedOrEliminatedInTournament(
        EnrollmentStatus status)
    {
        var battle = CreateBattle();
        var tournament = battle.Round.Tournament;
        var enrollment = tournament.Enrollments.Single(item => item.Player.Id == battle.PlayerA.Id);
        typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(enrollment, status);
        _tournaments.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _enrollments.Setup(repository => repository.GetAll(It.Is<EnrollmentFilter>(filter =>
            filter.PlayerId == battle.PlayerA.Id && filter.TournamentId == tournament.Id))).Returns([enrollment]);
        _battles.Setup(repository => repository.GetAll(It.Is<BattleFilter>(filter =>
            filter.TournamentId == tournament.Id))).Returns([battle]);

        var (battles, notification) = CreateService().GetBattles(battle.PlayerA.Id, Role.Player,
            new GetBattlesQuery(tournament.Id));

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(battle.Id, battles!.Single().Id);
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(999)]
    public void Should_ReturnForbidden_When_UnknownRoleConsultsTournamentBattles(int roleValue)
    {
        var battle = CreateBattle();
        var tournament = battle.Round.Tournament;
        var player = battle.PlayerA;
        var enrollment = tournament.Enrollments.Single(item => item.Player.Id == player.Id);
        var tournaments = new Mock<ITournamentRepository>(MockBehavior.Strict);
        var battles = new Mock<IBattleRepository>(MockBehavior.Strict);
        var enrollments = new Mock<IEnrollmentRepository>(MockBehavior.Strict);
        tournaments.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        enrollments.Setup(repository => repository.GetAll(It.Is<EnrollmentFilter>(filter =>
            filter.PlayerId == player.Id && filter.TournamentId == tournament.Id))).Returns([enrollment]);
        battles.Setup(repository => repository.GetAll(It.Is<BattleFilter>(filter =>
            filter.TournamentId == tournament.Id && filter.Status == null && filter.Round == null
            && filter.PlayerId == null))).Returns([battle]);
        var service = new BattleService(battles.Object, _skills.Object, _declaredSkills.Object,
            enrollments.Object, tournaments.Object, _eloRules.Object, _eloCalculator.Object);

        var (response, notification) = service.GetBattles(player.Id, (Role)roleValue,
            new GetBattlesQuery(tournament.Id));

        Assert.IsNull(response);
        var error = notification.Errors.Single();
        Assert.AreEqual(NotificationErrorKind.Forbidden, error.Kind);
        Assert.AreEqual("El usuario no puede consultar las batallas de este torneo.", error.Message);
        tournaments.Verify(repository => repository.GetById(tournament.Id), Times.Once);
        tournaments.VerifyNoOtherCalls();
        enrollments.Verify(repository => repository.GetAll(It.IsAny<EnrollmentFilter>()), Times.Never);
        enrollments.VerifyNoOtherCalls();
        battles.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Should_PassFiltersToRepository_When_BattlesQueryHasStatusRoundAndPlayer()
    {
        var battle = CreateBattle();
        var tournament = battle.Round.Tournament;
        _tournaments.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _battles.Setup(repository => repository.GetAll(It.Is<BattleFilter>(filter =>
                filter.TournamentId == tournament.Id && filter.Status == BattleStatus.Pending && filter.Round == 1
                && filter.PlayerId == battle.PlayerA.Id)))
            .Returns([battle]);

        var (battles, notification) = CreateService().GetBattles(Guid.NewGuid(), Role.Administrator,
            new GetBattlesQuery(tournament.Id, "Pending", 1, battle.PlayerA.Id));

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(battle.Id, battles!.Single().Id);
        _battles.VerifyAll();
    }

    [TestMethod]
    [DataRow("unknown", null)]
    [DataRow("999", null)]
    [DataRow(null, 0)]
    [DataRow(null, -1)]
    public void Should_ReturnValidationError_When_BattlesQueryFiltersAreInvalid(string? status, int? round)
    {
        var (battles, notification) = CreateService().GetBattles(Guid.NewGuid(), Role.Administrator,
            new GetBattlesQuery(Guid.NewGuid(), status, round));

        Assert.IsNull(battles);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors.Single().Kind);
        _tournaments.VerifyNoOtherCalls();
        _battles.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_BattleDetailDoesNotExist()
    {
        var battleId = Guid.NewGuid();
        _battles.Setup(repository => repository.GetById(battleId)).Returns((Battle?)null);

        var (detail, notification) = CreateService().GetBattle(Guid.NewGuid(), Role.Administrator, battleId);

        Assert.IsNull(detail);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
    }

    [TestMethod]
    public void Should_ReturnForbidden_When_OrganizerDoesNotOwnBattleDetailTournament()
    {
        var battle = CreateBattle();
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);

        var (detail, notification) = CreateService().GetBattle(Guid.NewGuid(), Role.Organizer, battle.Id);

        Assert.IsNull(detail);
        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors.Single().Kind);
    }

    [TestMethod]
    public void Should_ReturnForbidden_When_PlayerDoesNotParticipateInBattleDetailTournament()
    {
        var battle = CreateBattle();
        var outsiderId = Guid.NewGuid();
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);
        _enrollments.Setup(repository => repository.GetAll(It.Is<EnrollmentFilter>(filter =>
            filter.PlayerId == outsiderId && filter.TournamentId == battle.Round.Tournament.Id))).Returns([]);

        var (detail, notification) = CreateService().GetBattle(outsiderId, Role.Player, battle.Id);

        Assert.IsNull(detail);
        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors.Single().Kind);
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(999)]
    public void Should_ReturnForbidden_When_UnknownRoleConsultsBattleDetail(int roleValue)
    {
        var battle = CreateBattle();
        var player = battle.PlayerA;
        var battles = new Mock<IBattleRepository>(MockBehavior.Strict);
        var enrollments = new Mock<IEnrollmentRepository>(MockBehavior.Strict);
        battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);
        var service = new BattleService(battles.Object, _skills.Object, _declaredSkills.Object,
            enrollments.Object, _tournaments.Object, _eloRules.Object, _eloCalculator.Object);

        var (detail, notification) = service.GetBattle(player.Id, (Role)roleValue, battle.Id);

        Assert.IsNull(detail);
        var error = notification.Errors.Single();
        Assert.AreEqual(NotificationErrorKind.Forbidden, error.Kind);
        Assert.AreEqual("El usuario no puede consultar las batallas de este torneo.", error.Message);
        battles.Verify(repository => repository.GetById(battle.Id), Times.Once);
        battles.VerifyNoOtherCalls();
        enrollments.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(EnrollmentStatus.Accepted)]
    [DataRow(EnrollmentStatus.Eliminated)]
    public void Should_ReturnBattleDetail_When_PlayerParticipatesInTournamentButNotInBattle(EnrollmentStatus status)
    {
        var battle = CreateBattle();
        var tournament = battle.Round.Tournament;
        var enrollment = tournament.Enrollments.First(item =>
            item.Player.Id != battle.PlayerA.Id && item.Player.Id != battle.PlayerB.Id);
        if(status == EnrollmentStatus.Eliminated)
        {
            Assert.IsFalse(enrollment.Eliminate().HasErrors);
        }

        var battles = new Mock<IBattleRepository>(MockBehavior.Strict);
        var enrollments = new Mock<IEnrollmentRepository>(MockBehavior.Strict);
        battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);
        enrollments.Setup(repository => repository.GetAll(It.Is<EnrollmentFilter>(filter =>
            filter.PlayerId == enrollment.Player.Id && filter.TournamentId == tournament.Id)))
            .Returns([enrollment]);
        var service = new BattleService(battles.Object, _skills.Object, _declaredSkills.Object,
            enrollments.Object, _tournaments.Object, _eloRules.Object, _eloCalculator.Object);

        var (detail, notification) = service.GetBattle(enrollment.Player.Id, Role.Player, battle.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(detail);
        Assert.AreEqual(battle.Id, detail.Id);
        battles.VerifyAll();
        battles.VerifyNoOtherCalls();
        enrollments.VerifyAll();
        enrollments.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Should_ReturnBattleDetailWithLaunchesInTurnOrder_When_ActorCanConsultBattle()
    {
        var battle = CreateBattle();
        var firstPlayer = battle.CurrentPlayer!;
        var secondPlayer = battle.PlayerA.Id == firstPlayer.Id ? battle.PlayerB : battle.PlayerA;
        var skill = CreateSkill();
        var firstLaunchAt = new DateTime(2026, 10, 2, 18, 0, 0, DateTimeKind.Utc);
        var secondLaunchAt = firstLaunchAt.AddMinutes(1);
        var firstDeclaration = PlayerSkill.Create(firstPlayer, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill;
        var secondDeclaration = PlayerSkill.Create(secondPlayer, skill, 3, new DateOnly(2026, 10, 2)).PlayerSkill;
        Assert.IsFalse(battle.LaunchSkill(firstPlayer.Id, skill, firstDeclaration, firstLaunchAt).Notification.HasErrors);
        Assert.IsFalse(battle.LaunchSkill(secondPlayer.Id, skill, secondDeclaration, secondLaunchAt).Notification.HasErrors);
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);

        var (detail, notification) = CreateService().GetBattle(Guid.NewGuid(), Role.Administrator, battle.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(detail);
        Assert.AreEqual(battle.Id, detail.Id);
        Assert.AreEqual(1, detail.Round);
        Assert.AreEqual(battle.PlayerA.Nickname, detail.PlayerA.Nickname);
        Assert.AreEqual(battle.PlayerB.Nickname, detail.PlayerB.Nickname);
        Assert.AreEqual("Pending", detail.Status);
        Assert.AreEqual(firstPlayer.Nickname, detail.CurrentPlayerNickname);
        Assert.IsNull(detail.WinnerNickname);
        Assert.IsNull(detail.Comment);
        Assert.IsNull(detail.EloChangePlayerA);
        Assert.IsNull(detail.EloChangePlayerB);
        Assert.HasCount(2, detail.Launches);
        Assert.AreEqual(1, detail.Launches[0].TurnNumber);
        Assert.AreEqual(firstPlayer.Nickname, detail.Launches[0].PlayerNickname);
        Assert.AreEqual(skill.Id, detail.Launches[0].SkillId);
        Assert.AreEqual(skill.Name, detail.Launches[0].SkillName);
        Assert.AreEqual(firstLaunchAt, detail.Launches[0].LaunchedAt);
        Assert.AreEqual(2, detail.Launches[1].TurnNumber);
        Assert.AreEqual(secondPlayer.Nickname, detail.Launches[1].PlayerNickname);
        Assert.AreEqual(secondLaunchAt, detail.Launches[1].LaunchedAt);
    }

    [TestMethod]
    public void Should_ReturnResolutionData_When_BattleDetailIsFinished()
    {
        var battle = CreateBattle();
        const string comment = "The opponent did not appear for the battle.";
        Assert.IsFalse(battle.Resolve(battle.PlayerA.Id, comment, 16, -16).HasErrors);
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);

        var (detail, notification) = CreateService().GetBattle(battle.Round.Tournament.Organizer.Id,
            Role.Organizer, battle.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(detail);
        Assert.AreEqual("Finished", detail.Status);
        Assert.IsNull(detail.CurrentPlayerNickname);
        Assert.AreEqual(battle.PlayerA.Nickname, detail.WinnerNickname);
        Assert.AreEqual(comment, detail.Comment);
        Assert.AreEqual(16, detail.EloChangePlayerA);
        Assert.AreEqual(-16, detail.EloChangePlayerB);
        Assert.IsEmpty(detail.Launches);
    }

    private void SetupRule(Battle battle, int kFactor)
    {
        var (rule, _) = EloRule.Create("Regla de prueba", kFactor);
        Assert.IsNotNull(rule);
        _eloRules.Setup(repository => repository.GetById(battle.Round.Tournament.EloRuleId)).Returns(rule);
    }

    private BattleService CreateService()
    {
        return new BattleService(_battles.Object, _skills.Object, _declaredSkills.Object,
            _enrollments.Object, _tournaments.Object, _eloRules.Object, _eloCalculator.Object);
    }

    private static Battle CreateBattle()
    {
        var organizer = CreateUser("organizer", Role.Organizer);
        var tournament = Tournament.Create("TORNEO1", "Copa FarmeORT", "Tournament description for a battle",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(14), 4, organizer, EloRule.StandardId).Tournament!;
        var players = Enumerable.Range(1, 4).Select(number => CreateUser($"player{number}", Role.Player)).ToList();
        foreach(var player in players)
        {
            Assert.IsNotNull(Enrollment.Create(player, tournament, DateTime.UtcNow, false,
                tournament.Enrollments.Count, []).Enrollment);
        }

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

    [TestMethod]
    public void Should_CalculateEloWithTournamentRuleKFactor_When_ResolvingBattle()
    {
        var battle = CreateBattle();
        var loserEnrollment = battle.Round.Tournament.Enrollments.Single(enrollment =>
            enrollment.Player.Id == battle.PlayerB.Id);
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);
        _enrollments.Setup(repository => repository.GetAcceptedByTournamentId(battle.Round.Tournament.Id))
            .Returns([loserEnrollment]);
        SetupRule(battle, 64);
        _eloCalculator.Setup(calculator => calculator.Calculate(battle.PlayerA, battle.PlayerB, 64))
            .Returns((1232, 1168));

        var (response, notification) = CreateService().ResolveBattle(battle.Round.Tournament.Organizer.Id,
            battle.Id, new ResolveBattleRequest(battle.PlayerA.Id, "The opponent did not appear for the battle."));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(response);
        Assert.AreEqual(32, response.EloChangePlayerA);
        Assert.AreEqual(-32, response.EloChangePlayerB);
        Assert.AreEqual(1232, response.NewEloPlayerA);
        Assert.AreEqual(1168, response.NewEloPlayerB);
        _eloRules.VerifyAll();
        _eloCalculator.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnNotFoundAndNotSave_When_TournamentRuleDoesNotExist()
    {
        var battle = CreateBattle();
        var loserEnrollment = battle.Round.Tournament.Enrollments.Single(enrollment =>
            enrollment.Player.Id == battle.PlayerB.Id);
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);
        _enrollments.Setup(repository => repository.GetAcceptedByTournamentId(battle.Round.Tournament.Id))
            .Returns([loserEnrollment]);
        _eloRules.Setup(repository => repository.GetById(battle.Round.Tournament.EloRuleId))
            .Returns((EloRule?)null);

        var (response, notification) = CreateService().ResolveBattle(battle.Round.Tournament.Organizer.Id,
            battle.Id, new ResolveBattleRequest(battle.PlayerA.Id, "The opponent did not appear for the battle."));

        Assert.IsNull(response);
        CollectionAssert.AreEqual(new[] { "No se encontró la regla de ELO del torneo." },
            notification.Errors.Select(error => error.Message).ToArray());
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
        _eloCalculator.Verify(calculator => calculator.Calculate(It.IsAny<User>(), It.IsAny<User>(),
            It.IsAny<int>()), Times.Never);
        _battles.Verify(repository => repository.SaveResolution(), Times.Never);
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        Assert.AreEqual(EnrollmentStatus.Accepted, loserEnrollment.Status);
    }

    [TestMethod]
    public void Should_RecordWinnerAndEliminateLoserWithoutEloChange_When_RuleKFactorIsZero()
    {
        var battle = CreateBattle();
        var loserEnrollment = battle.Round.Tournament.Enrollments.Single(enrollment =>
            enrollment.Player.Id == battle.PlayerB.Id);
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);
        _enrollments.Setup(repository => repository.GetAcceptedByTournamentId(battle.Round.Tournament.Id))
            .Returns([loserEnrollment]);
        SetupRule(battle, 0);
        _eloCalculator.Setup(calculator => calculator.Calculate(battle.PlayerA, battle.PlayerB, 0))
            .Returns((battle.PlayerA.Elo, battle.PlayerB.Elo));
        var winnerEloBefore = battle.PlayerA.Elo;
        var loserEloBefore = battle.PlayerB.Elo;

        var (response, notification) = CreateService().ResolveBattle(battle.Round.Tournament.Organizer.Id,
            battle.Id, new ResolveBattleRequest(battle.PlayerA.Id, "The opponent did not appear for the battle."));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(response);
        Assert.AreEqual("Finished", response.Status);
        Assert.AreEqual(battle.PlayerA.Nickname, response.WinnerNickname);
        Assert.AreEqual(0, response.EloChangePlayerA);
        Assert.AreEqual(0, response.EloChangePlayerB);
        Assert.AreEqual(winnerEloBefore, battle.PlayerA.Elo);
        Assert.AreEqual(loserEloBefore, battle.PlayerB.Elo);
        Assert.AreEqual(EnrollmentStatus.Eliminated, loserEnrollment.Status);
        _battles.Verify(repository => repository.SaveResolution(), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnConflictWithoutSaving_When_LaunchBattleBelongsToSuspendedTournament()
    {
        var battle = CreateBattle();
        var player = battle.CurrentPlayer!;
        var skill = CreateSkill();
        var declaration = PlayerSkill.Create(player, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill!;
        Assert.IsFalse(battle.Round.Tournament.Suspend("Corte de luz en el estadio").HasErrors);
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);
        _skills.Setup(repository => repository.GetById(skill.Id)).Returns(skill);
        _declaredSkills.Setup(repository => repository.GetByPlayerAndSkill(player.Id, skill.Id)).Returns(declaration);

        var (response, notification) = CreateService().LaunchSkill(player.Id, battle.Id,
            new LaunchSkillRequest(skill.Id));

        Assert.IsNull(response);
        Assert.AreEqual("Las batallas de un torneo suspendido no se pueden jugar.", notification.Errors.Single().Message);
        _battles.Verify(repository => repository.AddLaunch(It.IsAny<SkillLaunch>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnConflictWithoutSaving_When_ResolvedBattleBelongsToSuspendedTournament()
    {
        var battle = CreateBattle();
        Assert.IsFalse(battle.Round.Tournament.Suspend("Corte de luz en el estadio").HasErrors);
        _battles.Setup(repository => repository.GetById(battle.Id)).Returns(battle);

        var (response, notification) = CreateService().ResolveBattle(battle.Round.Tournament.Organizer.Id,
            battle.Id, new ResolveBattleRequest(battle.PlayerA.Id, "The opponent did not appear for the battle."));

        Assert.IsNull(response);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        _battles.Verify(repository => repository.SaveResolution(), Times.Never);
        _eloCalculator.Verify(calculator => calculator.Calculate(It.IsAny<User>(), It.IsAny<User>(), It.IsAny<int>()),
            Times.Never);
    }
}
