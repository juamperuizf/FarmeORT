using BusinessLogic;
using Domain.Battles;
using Domain.Entities;
using Domain.Enums;
using Domain.Matchmaking;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class TournamentServiceTests
{
    private readonly Mock<ITournamentRepository> _tournamentRepository = new();
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();
    private readonly Mock<IEloRuleRepository> _eloRuleRepository = new(MockBehavior.Strict);
    private readonly Mock<IAuditTrail> _auditTrail = new(MockBehavior.Strict);

    private static CreateTournamentRequest ValidRequest(Guid organizerId)
    {
        return new CreateTournamentRequest("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizerId, EloRule.StandardId);
    }

    private static User CreateOrganizer()
    {
        var (organizer, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag",
            "hashed-value", new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(organizer);
        return organizer;
    }

    private TournamentService CreateService()
    {
        return new TournamentService(_tournamentRepository.Object, _userRepository.Object, _enrollmentRepository.Object,
            _eloRuleRepository.Object, _auditTrail.Object);
    }

    private void AllowStandardRule()
    {
        var (rule, _) = EloRule.Create(EloRule.StandardName, EloRule.StandardKFactor);
        _eloRuleRepository.Setup(r => r.GetById(EloRule.StandardId)).Returns(rule);
    }

    private void AllowAnyAuditRecord()
    {
        _auditTrail.Setup(audit => audit.Record(It.IsAny<AuditedEntity>(), It.IsAny<Guid>(), It.IsAny<string>(),
            It.IsAny<Guid>()));
    }

    [TestMethod]
    public void Should_CreateOpenTournament_When_DataIsValid()
    {
        AllowStandardRule();
        AllowAnyAuditRecord();
        var organizer = CreateOrganizer();
        _userRepository.Setup(r => r.GetById(organizer.Id)).Returns(organizer);
        var service = CreateService();

        var (tournament, notification) = service.CreateTournament(Guid.NewGuid(), ValidRequest(organizer.Id));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(tournament);
        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
        Assert.AreEqual(organizer.Id, tournament.Organizer.Id);
        _tournamentRepository.Verify(r => r.Add(tournament), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnError_When_CodeIsAlreadyRegistered()
    {
        AllowStandardRule();
        var organizer = CreateOrganizer();
        _userRepository.Setup(r => r.GetById(organizer.Id)).Returns(organizer);
        _tournamentRepository.Setup(r => r.ExistsByCode("TORNEO1")).Returns(true);
        var service = CreateService();

        var (tournament, notification) = service.CreateTournament(Guid.NewGuid(), ValidRequest(organizer.Id));

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        _tournamentRepository.Verify(r => r.Add(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnErrorWithoutThrowing_When_OrganizerDoesNotExist()
    {
        _userRepository.Setup(r => r.GetById(It.IsAny<Guid>())).Returns((User?)null);
        var service = CreateService();

        var (tournament, notification) = service.CreateTournament(Guid.NewGuid(), ValidRequest(Guid.NewGuid()));

        Assert.IsNull(tournament);
        Assert.HasCount(1, notification.Errors);
        Assert.AreEqual("El organizador debe ser un usuario existente.", notification.Errors[0].Message);
    }

    [TestMethod]
    public void Should_ReturnError_When_OrganizerDoesNotHaveOrganizerRole()
    {
        AllowStandardRule();
        var (player, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashed-value", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(player);
        _userRepository.Setup(r => r.GetById(player.Id)).Returns(player);
        var service = CreateService();

        var (tournament, notification) = service.CreateTournament(Guid.NewGuid(), ValidRequest(player.Id));

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_NotPersist_When_TournamentDataIsInvalid()
    {
        var organizer = CreateOrganizer();
        _userRepository.Setup(r => r.GetById(organizer.Id)).Returns(organizer);
        var service = CreateService();
        var request = new CreateTournamentRequest("AB", "Copa", "corta", DateTime.Now, DateTime.Now, 3,
            organizer.Id);

        var (tournament, notification) = service.CreateTournament(Guid.NewGuid(), request);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
        _tournamentRepository.Verify(r => r.Add(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnRepositoryTournaments_When_GettingTournamentsAsAnonymous()
    {
        var organizer = CreateOrganizer();
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer, EloRule.StandardId);
        Assert.IsNotNull(tournament);
        _tournamentRepository.Setup(r => r.GetAll(It.IsAny<TournamentFilter>())).Returns([tournament]);
        var service = CreateService();

        var tournaments = service.GetTournaments(new GetTournamentsQuery(), isAuthenticated: false);

        CollectionAssert.AreEqual(new[] { tournament }, tournaments.ToArray());
        _tournamentRepository.Verify(r => r.GetAll(It.Is<TournamentFilter>(f =>
            f.VisibleStatuses.Count == 4
            && f.VisibleStatuses.Contains(TournamentStatus.Open)
            && f.VisibleStatuses.Contains(TournamentStatus.InProgress)
            && f.VisibleStatuses.Contains(TournamentStatus.Suspended)
            && f.VisibleStatuses.Contains(TournamentStatus.Finished)
            && !f.VisibleStatuses.Contains(TournamentStatus.Cancelled))), Times.Once);
    }

    [TestMethod]
    public void Should_IncludeCancelled_When_GettingTournamentsAsAuthenticated()
    {
        _tournamentRepository.Setup(r => r.GetAll(It.IsAny<TournamentFilter>())).Returns([]);
        var service = CreateService();

        service.GetTournaments(new GetTournamentsQuery(), isAuthenticated: true);

        _tournamentRepository.Verify(r => r.GetAll(It.Is<TournamentFilter>(f =>
            f.VisibleStatuses.Count == 5 && f.VisibleStatuses.Contains(TournamentStatus.Suspended)
            && f.VisibleStatuses.Contains(TournamentStatus.Cancelled))), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnRepositoryTournament_When_TournamentExistsAndIsVisible()
    {
        var organizer = CreateOrganizer();
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer, EloRule.StandardId);
        Assert.IsNotNull(tournament);
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        var service = CreateService();

        var (found, notification) = service.GetTournament(tournament.Id, isAuthenticated: false);

        Assert.AreEqual(tournament, found);
        Assert.IsFalse(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_TournamentDoesNotExist()
    {
        var service = CreateService();

        var (found, notification) = service.GetTournament(Guid.NewGuid(), isAuthenticated: false);

        Assert.IsNull(found);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_TournamentIsCancelledAndCallerIsAnonymous()
    {
        var organizer = CreateOrganizer();
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer, EloRule.StandardId);
        Assert.IsNotNull(tournament);

        // Tournament.Cancel() todavía no existe (llega en PR #13); se fuerza el estado por reflection
        // solo para este test, sin anticipar ese diseño en producción.
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, TournamentStatus.Cancelled);
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        var service = CreateService();

        var (found, notification) = service.GetTournament(tournament.Id, isAuthenticated: false);

        Assert.IsNull(found);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
    }

    [TestMethod]
    public void Should_ReturnTournament_When_TournamentIsCancelledAndCallerIsAuthenticated()
    {
        var organizer = CreateOrganizer();
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer, EloRule.StandardId);
        Assert.IsNotNull(tournament);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, TournamentStatus.Cancelled);
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        var service = CreateService();

        var (found, notification) = service.GetTournament(tournament.Id, isAuthenticated: true);

        Assert.AreEqual(tournament, found);
        Assert.IsFalse(notification.HasErrors);
    }

    [TestMethod]
    public void Should_FilterByParsedStatus_When_StatusQueryValueIsValid()
    {
        _tournamentRepository.Setup(r => r.GetAll(It.IsAny<TournamentFilter>())).Returns([]);
        var service = CreateService();

        service.GetTournaments(new GetTournamentsQuery(status: "Open"), isAuthenticated: false);

        _tournamentRepository.Verify(r => r.GetAll(It.Is<TournamentFilter>(f =>
            f.Status == TournamentStatus.Open)), Times.Once);
    }

    private static UpdateTournamentRequest ValidUpdateRequest(Guid organizerId)
    {
        return new UpdateTournamentRequest("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            DateTime.Now.AddDays(10), DateTime.Now.AddDays(30), 32, organizerId);
    }

    [TestMethod]
    public void Should_RejectCapacityReduction_When_AcceptedEnrollmentsExceedNewCapacity()
    {
        var organizer = CreateOrganizer();
        var tournament = CreateTournament(organizer);
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        _userRepository.Setup(r => r.GetById(organizer.Id)).Returns(organizer);
        _enrollmentRepository.Setup(r => r.CountAccepted(tournament.Id)).Returns(5);
        var request = new UpdateTournamentRequest("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            tournament.StartDate, tournament.EndDate, 4, organizer.Id);

        var (updated, notification) = CreateService().UpdateTournament(Guid.NewGuid(), tournament.Id, request);

        Assert.IsNull(updated);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(16, tournament.Capacity);
        _tournamentRepository.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_TournamentToUpdateDoesNotExist()
    {
        _tournamentRepository.Setup(r => r.GetById(It.IsAny<Guid>())).Returns((Tournament?)null);
        var service = CreateService();

        var (tournament, notification) = service.UpdateTournament(Guid.NewGuid(), Guid.NewGuid(),
            ValidUpdateRequest(Guid.NewGuid()));

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        Assert.AreEqual("No se encontró el torneo.", notification.Errors.Single().Message);
    }

    private static Tournament CreateTournament(User organizer)
    {
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16,
            organizer, EloRule.StandardId);
        Assert.IsNotNull(tournament);
        return tournament;
    }

    [TestMethod]
    public void Should_ReturnError_When_OrganizerToAssignDoesNotExist()
    {
        var tournament = CreateTournament(CreateOrganizer());
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        _userRepository.Setup(r => r.GetById(It.IsAny<Guid>())).Returns((User?)null);
        var service = CreateService();

        var (updated, notification) = service.UpdateTournament(Guid.NewGuid(), tournament.Id,
            ValidUpdateRequest(Guid.NewGuid()));

        Assert.IsNull(updated);
        Assert.AreEqual("El organizador debe ser un usuario existente.", notification.Errors.Single().Message);
        _tournamentRepository.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void Should_UpdateAndPersistTournament_When_RequestIsValid()
    {
        AllowAnyAuditRecord();
        var tournament = CreateTournament(CreateOrganizer());
        var newOrganizer = CreateOrganizer();
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        _userRepository.Setup(r => r.GetById(newOrganizer.Id)).Returns(newOrganizer);
        var service = CreateService();

        var (updated, notification) = service.UpdateTournament(Guid.NewGuid(), tournament.Id,
            ValidUpdateRequest(newOrganizer.Id));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(updated);
        Assert.AreEqual("TORNEO1", updated.Code);
        Assert.AreEqual("Copa FarmeORT 2", updated.Name);
        Assert.AreEqual(32, updated.Capacity);
        Assert.AreEqual(newOrganizer.Id, updated.Organizer.Id);
        _tournamentRepository.Verify(r => r.Update(tournament), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnDomainErrorsAndNotPersist_When_TournamentUpdateIsInvalid()
    {
        var organizer = CreateOrganizer();
        var tournament = CreateTournament(organizer);
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        _userRepository.Setup(r => r.GetById(organizer.Id)).Returns(organizer);
        var request = new UpdateTournamentRequest("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            DateTime.Now.AddDays(10), DateTime.Now.AddDays(30), 5, organizer.Id);
        var service = CreateService();

        var (updated, notification) = service.UpdateTournament(Guid.NewGuid(), tournament.Id, request);

        Assert.IsNull(updated);
        Assert.AreEqual("El cupo debe ser una potencia de dos entre 4 y 64.", notification.Errors.Single().Message);
        _tournamentRepository.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void Should_PassRequiredSkillIdToRepositoryFilter_When_QueryHasRequiredSkillId()
    {
        var skillId = Guid.NewGuid();
        _tournamentRepository.Setup(r => r.GetAll(It.IsAny<TournamentFilter>())).Returns([]);
        var service = CreateService();

        service.GetTournaments(new GetTournamentsQuery(requiredSkillId: skillId), isAuthenticated: false);

        _tournamentRepository.Verify(r => r.GetAll(It.Is<TournamentFilter>(f =>
            f.RequiredSkillId == skillId)), Times.Once);
    }

    private static User CreatePlayer()
    {
        var (player, _) = User.Create("Luis", "Perez", "luis@mail.com", "luisp",
            "hashed-value", new DateOnly(2000, 1, 1), Role.Player);
        Assert.IsNotNull(player);
        return player;
    }

    private static Enrollment CreateEnrollment(Tournament tournament)
    {
        var (enrollment, _) = Enrollment.Create(CreatePlayer(), tournament, DateTime.UtcNow, false, 0, []);
        Assert.IsNotNull(enrollment);
        return enrollment;
    }

    [TestMethod]
    public void Should_CancelTournamentAndPersistOnce_When_TournamentIsOpen()
    {
        AllowAnyAuditRecord();
        var tournament = CreateTournament(CreateOrganizer());
        IReadOnlyList<Enrollment> accepted = [CreateEnrollment(tournament), CreateEnrollment(tournament)];
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        _enrollmentRepository.Setup(r => r.GetAcceptedByTournamentId(tournament.Id)).Returns(accepted);

        var (cancelled, notification) = CreateService().CancelTournament(Guid.NewGuid(), tournament.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreSame(tournament, cancelled);
        Assert.AreEqual(TournamentStatus.Cancelled, tournament.Status);
        _tournamentRepository.Verify(r => r.Update(tournament), Times.Once);
        _enrollmentRepository.Verify(r => r.Update(It.IsAny<Enrollment>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_TournamentToCancelDoesNotExist()
    {
        _tournamentRepository.Setup(r => r.GetById(It.IsAny<Guid>())).Returns((Tournament?)null);

        var (tournament, notification) = CreateService().CancelTournament(Guid.NewGuid(), Guid.NewGuid());

        Assert.IsNull(tournament);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        Assert.AreEqual("No se encontró el torneo.", notification.Errors.Single().Message);
        _tournamentRepository.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    [DataRow(TournamentStatus.Finished)]
    [DataRow(TournamentStatus.Cancelled)]
    public void Should_NotPersist_When_TournamentCannotBeCancelled(TournamentStatus status)
    {
        var tournament = CreateTournament(CreateOrganizer());
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        _enrollmentRepository.Setup(r => r.GetAcceptedByTournamentId(tournament.Id)).Returns([]);

        var (cancelled, notification) = CreateService().CancelTournament(Guid.NewGuid(), tournament.Id);

        Assert.IsNull(cancelled);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(status, tournament.Status);
        _tournamentRepository.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void Should_CancelUnresolvedBattlesAndPersistOnce_When_TournamentIsInProgress()
    {
        AllowAnyAuditRecord();
        var tournament = CreateTournamentWithRound();
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _enrollmentRepository.Setup(repository => repository.GetAcceptedByTournamentId(tournament.Id))
            .Returns(tournament.Enrollments);

        var (cancelled, notification) = CreateService().CancelTournament(Guid.NewGuid(), tournament.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreSame(tournament, cancelled);
        Assert.AreEqual(TournamentStatus.Cancelled, tournament.Status);
        Assert.AreEqual(BattleStatus.Finished, tournament.Rounds[0].Battles[0].Status);
        Assert.AreEqual(BattleStatus.Cancelled, tournament.Rounds[0].Battles[1].Status);
        Assert.IsTrue(tournament.Enrollments.All(enrollment => enrollment.Status == EnrollmentStatus.Cancelled));
        _tournamentRepository.Verify(repository => repository.Update(tournament), Times.Once);
        _enrollmentRepository.Verify(repository => repository.Update(It.IsAny<Enrollment>()), Times.Never);
    }

    private static Tournament CreateTournamentWithRound()
    {
        var tournament = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, CreateOrganizer(), EloRule.StandardId).Tournament!;
        var players = Enumerable.Range(1, 4).Select(number =>
            User.Create("Ana", "Gomez", $"player{number}@mail.com", $"player{number}",
                "hashed-value", new DateOnly(1990, 1, 1), Role.Player).User!).ToList();
        for(var index = 0; index < 4; index++)
        {
            Enrollment.Create(players[index], tournament, DateTime.UtcNow, false, index, []);
        }

        var selector = new Mock<IRandomPlayerSelector>();
        selector.Setup(random => random.Select(It.IsAny<User>(), It.IsAny<User>())).Returns((User playerA, User _) => playerA);
        var round = tournament.GenerateRound(players, new EloDescendingPairing(), selector.Object).Round!;
        typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(round.Battles[0], BattleStatus.Finished);
        return tournament;
    }

    [TestMethod]
    public void Should_FinishTournamentAndPersistOnce_When_OrganizerOwnsTournament()
    {
        AllowAnyAuditRecord();
        var (tournament, champion) = CreateTournamentReadyToFinish();
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _enrollmentRepository.Setup(repository => repository.GetAcceptedByTournamentId(tournament.Id))
            .Returns([champion]);

        var (response, notification) = CreateService().FinishTournament(tournament.Organizer.Id, tournament.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(response);
        Assert.AreEqual(tournament.Id, response.Id);
        Assert.AreEqual("Finished", response.Status);
        Assert.AreEqual(champion.Player.Id, response.ChampionId);
        Assert.AreEqual(champion.Player.Nickname, response.ChampionNickname);
        Assert.AreEqual(TournamentStatus.Finished, tournament.Status);
        Assert.AreSame(champion.Player, tournament.Champion);
        _tournamentRepository.Verify(repository => repository.Update(tournament), Times.Once);
        _enrollmentRepository.Verify(repository => repository.Update(It.IsAny<Enrollment>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_TournamentToFinishDoesNotExist()
    {
        _tournamentRepository.Setup(repository => repository.GetById(It.IsAny<Guid>())).Returns((Tournament?)null);

        var (response, notification) = CreateService().FinishTournament(Guid.NewGuid(), Guid.NewGuid());

        Assert.IsNull(response);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        Assert.AreEqual("No se encontró el torneo.", notification.Errors.Single().Message);
        _tournamentRepository.Verify(repository => repository.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnForbiddenWithoutSaving_When_ActorIsNotTournamentOrganizer()
    {
        var (tournament, champion) = CreateTournamentReadyToFinish();
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _enrollmentRepository.Setup(repository => repository.GetAcceptedByTournamentId(tournament.Id))
            .Returns([champion]);

        var (response, notification) = CreateService().FinishTournament(Guid.NewGuid(), tournament.Id);

        Assert.IsNull(response);
        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors.Single().Kind);
        Assert.AreEqual("Solo el organizador del torneo puede finalizar este torneo.", notification.Errors.Single().Message);
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        Assert.IsNull(tournament.Champion);
        _tournamentRepository.Verify(repository => repository.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void Should_NotPersist_When_TournamentCannotBeFinished()
    {
        var tournament = CreateTournament(CreateOrganizer());
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);
        _enrollmentRepository.Setup(repository => repository.GetAcceptedByTournamentId(tournament.Id)).Returns([]);

        var (response, notification) = CreateService().FinishTournament(tournament.Organizer.Id, tournament.Id);

        Assert.IsNull(response);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.First().Kind);
        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
        Assert.IsNull(tournament.Champion);
        _tournamentRepository.Verify(repository => repository.Update(It.IsAny<Tournament>()), Times.Never);
    }

    private static (Tournament Tournament, Enrollment Champion) CreateTournamentReadyToFinish()
    {
        var tournament = CreateTournamentWithRound();
        foreach(var battle in tournament.Rounds.SelectMany(round => round.Battles))
        {
            typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, BattleStatus.Finished);
        }

        // La eliminación de perdedores llega por Resolve Battle; este fixture representa el estado final.
        foreach(var eliminated in tournament.Enrollments.Skip(1))
        {
            typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(eliminated, EnrollmentStatus.Eliminated);
        }

        return (tournament, tournament.Enrollments[0]);
    }

    [TestMethod]
    public void Should_CreateTournamentWithGivenRule_When_RuleExists()
    {
        AllowAnyAuditRecord();
        var organizer = CreateOrganizer();
        var (rule, _) = EloRule.Create("Intensiva", 48);
        Assert.IsNotNull(rule);
        _userRepository.Setup(r => r.GetById(organizer.Id)).Returns(organizer);
        _eloRuleRepository.Setup(r => r.GetById(rule.Id)).Returns(rule);
        var request = new CreateTournamentRequest("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer.Id, rule.Id);

        var (tournament, notification) = CreateService().CreateTournament(Guid.NewGuid(), request);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(tournament);
        Assert.AreEqual(rule.Id, tournament.EloRuleId);
        _eloRuleRepository.VerifyAll();
        _tournamentRepository.Verify(r => r.Add(tournament), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnErrorAndNotPersist_When_RuleToAssignOnCreateDoesNotExist()
    {
        var organizer = CreateOrganizer();
        var ruleId = Guid.NewGuid();
        _userRepository.Setup(r => r.GetById(organizer.Id)).Returns(organizer);
        _eloRuleRepository.Setup(r => r.GetById(ruleId)).Returns((EloRule?)null);
        var request = new CreateTournamentRequest("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer.Id, ruleId);

        var (tournament, notification) = CreateService().CreateTournament(Guid.NewGuid(), request);

        Assert.IsNull(tournament);
        CollectionAssert.AreEqual(new[] { "La regla de ELO debe ser una regla existente." },
            notification.Errors.Select(error => error.Message).ToArray());
        _tournamentRepository.Verify(r => r.Add(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnErrorAndNotPersist_When_RuleIsMissingOnCreate()
    {
        var organizer = CreateOrganizer();
        _userRepository.Setup(r => r.GetById(organizer.Id)).Returns(organizer);
        var request = new CreateTournamentRequest("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer.Id);

        var (tournament, notification) = CreateService().CreateTournament(Guid.NewGuid(), request);

        Assert.IsNull(tournament);
        CollectionAssert.AreEqual(new[] { "La regla de ELO es obligatoria." },
            notification.Errors.Select(error => error.Message).ToArray());
        _tournamentRepository.Verify(r => r.Add(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void Should_UpdateTournamentRule_When_RequestGivesExistingRule()
    {
        AllowAnyAuditRecord();
        var organizer = CreateOrganizer();
        var tournament = CreateTournament(organizer);
        var (rule, _) = EloRule.Create("Intensiva", 48);
        Assert.IsNotNull(rule);
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        _userRepository.Setup(r => r.GetById(organizer.Id)).Returns(organizer);
        _eloRuleRepository.Setup(r => r.GetById(rule.Id)).Returns(rule);
        var request = new UpdateTournamentRequest("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            DateTime.Now.AddDays(10), DateTime.Now.AddDays(30), 32, organizer.Id, rule.Id);

        var (updated, notification) = CreateService().UpdateTournament(Guid.NewGuid(), tournament.Id, request);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(updated);
        Assert.AreEqual(rule.Id, updated.EloRuleId);
        _eloRuleRepository.VerifyAll();
        _tournamentRepository.Verify(r => r.Update(tournament), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnErrorAndNotPersist_When_RuleToAssignOnUpdateDoesNotExist()
    {
        var organizer = CreateOrganizer();
        var tournament = CreateTournament(organizer);
        var ruleId = Guid.NewGuid();
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        _userRepository.Setup(r => r.GetById(organizer.Id)).Returns(organizer);
        _eloRuleRepository.Setup(r => r.GetById(ruleId)).Returns((EloRule?)null);
        var request = new UpdateTournamentRequest("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            DateTime.Now.AddDays(10), DateTime.Now.AddDays(30), 32, organizer.Id, ruleId);

        var (updated, notification) = CreateService().UpdateTournament(Guid.NewGuid(), tournament.Id, request);

        Assert.IsNull(updated);
        CollectionAssert.AreEqual(new[] { "La regla de ELO debe ser una regla existente." },
            notification.Errors.Select(error => error.Message).ToArray());
        Assert.AreEqual(EloRule.StandardId, tournament.EloRuleId);
        _tournamentRepository.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void Should_SuspendTournamentAndPersistOnce_When_OrganizerSuspendsTournamentInProgress()
    {
        AllowAnyAuditRecord();
        var tournament = CreateTournamentWithRound();
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);

        var (suspended, notification) = CreateService().SuspendTournament(tournament.Organizer.Id, tournament.Id,
            "Corte de luz en el estadio");

        Assert.IsFalse(notification.HasErrors);
        Assert.AreSame(tournament, suspended);
        Assert.AreEqual(TournamentStatus.Suspended, tournament.Status);
        Assert.AreEqual("Corte de luz en el estadio", tournament.SuspensionReason);
        _tournamentRepository.Verify(repository => repository.Update(tournament), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_TournamentToSuspendDoesNotExist()
    {
        _tournamentRepository.Setup(repository => repository.GetById(It.IsAny<Guid>())).Returns((Tournament?)null);

        var (suspended, notification) = CreateService().SuspendTournament(Guid.NewGuid(), Guid.NewGuid(),
            "Corte de luz en el estadio");

        Assert.IsNull(suspended);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        Assert.AreEqual("No se encontró el torneo.", notification.Errors.Single().Message);
        _tournamentRepository.Verify(repository => repository.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnForbiddenWithoutSaving_When_ActorIsNotTheOrganizerOfTournamentToSuspend()
    {
        var tournament = CreateTournamentWithRound();
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);

        var (suspended, notification) = CreateService().SuspendTournament(Guid.NewGuid(), tournament.Id,
            "Corte de luz en el estadio");

        Assert.IsNull(suspended);
        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors.Single().Kind);
        Assert.AreEqual("Solo el organizador del torneo puede suspender este torneo.",
            notification.Errors.Single().Message);
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        _tournamentRepository.Verify(repository => repository.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void Should_NotPersist_When_TournamentCannotBeSuspended()
    {
        var tournament = CreateTournament(CreateOrganizer());
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);

        var (suspended, notification) = CreateService().SuspendTournament(tournament.Organizer.Id, tournament.Id,
            "Corte de luz en el estadio");

        Assert.IsNull(suspended);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
        _tournamentRepository.Verify(repository => repository.Update(It.IsAny<Tournament>()), Times.Never);
    }

    private static Tournament CreateSuspendedTournament()
    {
        var tournament = CreateTournamentWithRound();
        Assert.IsFalse(tournament.Suspend("Corte de luz en el estadio").HasErrors);
        return tournament;
    }

    [TestMethod]
    public void Should_ResumeTournamentAndPersistOnce_When_OrganizerResumesSuspendedTournament()
    {
        AllowAnyAuditRecord();
        var tournament = CreateSuspendedTournament();
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);

        var (resumed, notification) = CreateService().ResumeTournament(tournament.Organizer.Id, tournament.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreSame(tournament, resumed);
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        Assert.IsNull(tournament.SuspensionReason);
        _tournamentRepository.Verify(repository => repository.Update(tournament), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_TournamentToResumeDoesNotExist()
    {
        _tournamentRepository.Setup(repository => repository.GetById(It.IsAny<Guid>())).Returns((Tournament?)null);

        var (resumed, notification) = CreateService().ResumeTournament(Guid.NewGuid(), Guid.NewGuid());

        Assert.IsNull(resumed);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        Assert.AreEqual("No se encontró el torneo.", notification.Errors.Single().Message);
        _tournamentRepository.Verify(repository => repository.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnForbiddenWithoutSaving_When_ActorIsNotTheOrganizerOfTournamentToResume()
    {
        var tournament = CreateSuspendedTournament();
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);

        var (resumed, notification) = CreateService().ResumeTournament(Guid.NewGuid(), tournament.Id);

        Assert.IsNull(resumed);
        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors.Single().Kind);
        Assert.AreEqual("Solo el organizador del torneo puede reanudar este torneo.",
            notification.Errors.Single().Message);
        Assert.AreEqual(TournamentStatus.Suspended, tournament.Status);
        _tournamentRepository.Verify(repository => repository.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnTournament_When_TournamentIsSuspendedAndCallerIsAnonymous()
    {
        var tournament = CreateSuspendedTournament();
        _tournamentRepository.Setup(repository => repository.GetById(tournament.Id)).Returns(tournament);

        var (found, notification) = CreateService().GetTournament(tournament.Id, isAuthenticated: false);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreSame(tournament, found);
    }

    [TestMethod]
    public void Should_RecordCreationByActorBeforeSaving_When_TournamentIsCreated()
    {
        AllowStandardRule();
        var actorId = Guid.NewGuid();
        var organizer = CreateOrganizer();
        var calls = new List<string>();
        Guid? recordedId = null;
        _userRepository.Setup(r => r.GetById(organizer.Id)).Returns(organizer);
        _auditTrail.Setup(audit => audit.Record(AuditedEntity.Tournament, It.IsAny<Guid>(), "Tournament created.",
                actorId))
            .Callback<AuditedEntity, Guid, string, Guid>((_, id, _, _) =>
            {
                recordedId = id;
                calls.Add("record");
            });
        _tournamentRepository.Setup(r => r.Add(It.IsAny<Tournament>())).Callback(() => calls.Add("save"));

        var (tournament, notification) = CreateService().CreateTournament(actorId, ValidRequest(organizer.Id));

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(tournament!.Id, recordedId);
        CollectionAssert.AreEqual(new[] { "record", "save" }, calls);
        _auditTrail.VerifyAll();
    }

    [TestMethod]
    [DataRow(false, "Tournament updated.")]
    [DataRow(true, "Tournament updated and its Elo rule changed.")]
    public void Should_RecordUpdateByActorBeforeSaving_When_TournamentIsUpdated(bool changesRule, string expected)
    {
        var actorId = Guid.NewGuid();
        var organizer = CreateOrganizer();
        var tournament = CreateTournament(organizer);
        var (rule, _) = EloRule.Create("Intensiva", 48);
        Assert.IsNotNull(rule);
        var calls = new List<string>();
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        _userRepository.Setup(r => r.GetById(organizer.Id)).Returns(organizer);
        _eloRuleRepository.Setup(r => r.GetById(rule.Id)).Returns(rule);
        _auditTrail.Setup(audit => audit.Record(AuditedEntity.Tournament, tournament.Id, expected, actorId))
            .Callback(() => calls.Add("record"));
        _tournamentRepository.Setup(r => r.Update(tournament)).Callback(() => calls.Add("save"));
        var request = new UpdateTournamentRequest("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            tournament.StartDate, tournament.EndDate, 16, organizer.Id, changesRule ? rule.Id : null);

        var (updated, notification) = CreateService().UpdateTournament(actorId, tournament.Id, request);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(updated);
        CollectionAssert.AreEqual(new[] { "record", "save" }, calls);
        _auditTrail.VerifyAll();
    }

    [TestMethod]
    public void Should_RecordCancellationByActorBeforeSaving_When_TournamentIsCancelled()
    {
        var actorId = Guid.NewGuid();
        var tournament = CreateTournament(CreateOrganizer());
        var calls = new List<string>();
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        _enrollmentRepository.Setup(r => r.GetAcceptedByTournamentId(tournament.Id)).Returns([]);
        _auditTrail.Setup(audit => audit.Record(AuditedEntity.Tournament, tournament.Id, "Tournament cancelled.",
                actorId))
            .Callback(() => calls.Add("record"));
        _tournamentRepository.Setup(r => r.Update(tournament)).Callback(() => calls.Add("save"));

        var (cancelled, notification) = CreateService().CancelTournament(actorId, tournament.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreSame(tournament, cancelled);
        CollectionAssert.AreEqual(new[] { "record", "save" }, calls);
        _auditTrail.VerifyAll();
    }

    [TestMethod]
    public void Should_RecordFinishWithChampionBeforeSaving_When_TournamentIsFinished()
    {
        var (tournament, champion) = CreateTournamentReadyToFinish();
        var calls = new List<string>();
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        _enrollmentRepository.Setup(r => r.GetAcceptedByTournamentId(tournament.Id)).Returns([champion]);
        _auditTrail.Setup(audit => audit.Record(AuditedEntity.Tournament, tournament.Id,
                $"Tournament finished. Champion: {champion.Player.Nickname}.", tournament.Organizer.Id))
            .Callback(() => calls.Add("record"));
        _tournamentRepository.Setup(r => r.Update(tournament)).Callback(() => calls.Add("save"));

        var (response, notification) = CreateService().FinishTournament(tournament.Organizer.Id, tournament.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(response);
        CollectionAssert.AreEqual(new[] { "record", "save" }, calls);
        _auditTrail.VerifyAll();
    }

    [TestMethod]
    public void Should_RecordSuspensionWithReasonBeforeSaving_When_TournamentIsSuspended()
    {
        var tournament = CreateTournamentWithRound();
        var calls = new List<string>();
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        _auditTrail.Setup(audit => audit.Record(AuditedEntity.Tournament, tournament.Id,
                "Tournament suspended. Reason: Corte de luz en el estadio", tournament.Organizer.Id))
            .Callback(() => calls.Add("record"));
        _tournamentRepository.Setup(r => r.Update(tournament)).Callback(() => calls.Add("save"));

        var (suspended, notification) = CreateService().SuspendTournament(tournament.Organizer.Id, tournament.Id,
            "  Corte de luz en el estadio  ");

        Assert.IsFalse(notification.HasErrors);
        Assert.AreSame(tournament, suspended);
        CollectionAssert.AreEqual(new[] { "record", "save" }, calls);
        _auditTrail.VerifyAll();
    }

    [TestMethod]
    public void Should_RecordResumeByOrganizerBeforeSaving_When_TournamentIsResumed()
    {
        var tournament = CreateSuspendedTournament();
        var calls = new List<string>();
        _tournamentRepository.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        _auditTrail.Setup(audit => audit.Record(AuditedEntity.Tournament, tournament.Id, "Tournament resumed.",
                tournament.Organizer.Id))
            .Callback(() => calls.Add("record"));
        _tournamentRepository.Setup(r => r.Update(tournament)).Callback(() => calls.Add("save"));

        var (resumed, notification) = CreateService().ResumeTournament(tournament.Organizer.Id, tournament.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreSame(tournament, resumed);
        CollectionAssert.AreEqual(new[] { "record", "save" }, calls);
        _auditTrail.VerifyAll();
    }
}
