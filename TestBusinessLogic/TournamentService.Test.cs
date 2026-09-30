using BusinessLogic;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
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
    private readonly TransactionRunnerStub _transactions = new();

    private static CreateTournamentRequest ValidRequest(Guid organizerId)
    {
        return new CreateTournamentRequest("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizerId);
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
            _transactions);
    }

    [TestMethod]
    public async Task Should_CreateOpenTournament_When_DataIsValid()
    {
        var organizer = CreateOrganizer();
        _userRepository.Setup(r => r.GetByIdAsync(organizer.Id)).ReturnsAsync(organizer);
        var service = CreateService();

        var (tournament, notification) = await service.CreateTournament(ValidRequest(organizer.Id));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(tournament);
        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
        Assert.AreEqual(organizer.Id, tournament.Organizer.Id);
        _tournamentRepository.Verify(r => r.AddAsync(tournament), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnError_When_CodeIsAlreadyRegistered()
    {
        var organizer = CreateOrganizer();
        _userRepository.Setup(r => r.GetByIdAsync(organizer.Id)).ReturnsAsync(organizer);
        _tournamentRepository.Setup(r => r.ExistsByCodeAsync("TORNEO1")).ReturnsAsync(true);
        var service = CreateService();

        var (tournament, notification) = await service.CreateTournament(ValidRequest(organizer.Id));

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        _tournamentRepository.Verify(r => r.AddAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnErrorWithoutThrowing_When_OrganizerDoesNotExist()
    {
        _userRepository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((User?)null);
        var service = CreateService();

        var (tournament, notification) = await service.CreateTournament(ValidRequest(Guid.NewGuid()));

        Assert.IsNull(tournament);
        Assert.HasCount(1, notification.Errors);
        Assert.AreEqual("Organizer must reference an existing user.", notification.Errors[0].Message);
    }

    [TestMethod]
    public async Task Should_ReturnError_When_OrganizerDoesNotHaveOrganizerRole()
    {
        var (player, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashed-value", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(player);
        _userRepository.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);
        var service = CreateService();

        var (tournament, notification) = await service.CreateTournament(ValidRequest(player.Id));

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public async Task Should_NotPersist_When_TournamentDataIsInvalid()
    {
        var organizer = CreateOrganizer();
        _userRepository.Setup(r => r.GetByIdAsync(organizer.Id)).ReturnsAsync(organizer);
        var service = CreateService();
        var request = new CreateTournamentRequest("AB", "Copa", "corta", DateTime.Now, DateTime.Now, 3,
            organizer.Id);

        var (tournament, notification) = await service.CreateTournament(request);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
        _tournamentRepository.Verify(r => r.AddAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnRepositoryTournaments_When_GettingTournamentsAsAnonymous()
    {
        var organizer = CreateOrganizer();
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer);
        Assert.IsNotNull(tournament);
        _tournamentRepository.Setup(r => r.GetAllAsync(It.IsAny<TournamentFilter>())).ReturnsAsync([tournament]);
        var service = CreateService();

        var tournaments = await service.GetTournaments(new GetTournamentsQuery(), isAuthenticated: false);

        CollectionAssert.AreEqual(new[] { tournament }, tournaments.ToArray());
        _tournamentRepository.Verify(r => r.GetAllAsync(It.Is<TournamentFilter>(f =>
            f.VisibleStatuses.Count == 3
            && f.VisibleStatuses.Contains(TournamentStatus.Open)
            && f.VisibleStatuses.Contains(TournamentStatus.InProgress)
            && f.VisibleStatuses.Contains(TournamentStatus.Finished)
            && !f.VisibleStatuses.Contains(TournamentStatus.Cancelled))), Times.Once);
    }

    [TestMethod]
    public async Task Should_IncludeCancelled_When_GettingTournamentsAsAuthenticated()
    {
        _tournamentRepository.Setup(r => r.GetAllAsync(It.IsAny<TournamentFilter>())).ReturnsAsync([]);
        var service = CreateService();

        await service.GetTournaments(new GetTournamentsQuery(), isAuthenticated: true);

        _tournamentRepository.Verify(r => r.GetAllAsync(It.Is<TournamentFilter>(f =>
            f.VisibleStatuses.Count == 4 && f.VisibleStatuses.Contains(TournamentStatus.Cancelled))), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnRepositoryTournament_When_TournamentExistsAndIsVisible()
    {
        var organizer = CreateOrganizer();
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer);
        Assert.IsNotNull(tournament);
        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        var service = CreateService();

        var (found, notification) = await service.GetTournament(tournament.Id, isAuthenticated: false);

        Assert.AreEqual(tournament, found);
        Assert.IsFalse(notification.HasErrors);
    }

    [TestMethod]
    public async Task Should_ReturnNotFound_When_TournamentDoesNotExist()
    {
        var service = CreateService();

        var (found, notification) = await service.GetTournament(Guid.NewGuid(), isAuthenticated: false);

        Assert.IsNull(found);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
    }

    [TestMethod]
    public async Task Should_ReturnNotFound_When_TournamentIsCancelledAndCallerIsAnonymous()
    {
        var organizer = CreateOrganizer();
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer);
        Assert.IsNotNull(tournament);

        // Tournament.Cancel() todavía no existe (llega en PR #13); se fuerza el estado por reflection
        // solo para este test, sin anticipar ese diseño en producción.
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, TournamentStatus.Cancelled);
        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        var service = CreateService();

        var (found, notification) = await service.GetTournament(tournament.Id, isAuthenticated: false);

        Assert.IsNull(found);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
    }

    [TestMethod]
    public async Task Should_ReturnTournament_When_TournamentIsCancelledAndCallerIsAuthenticated()
    {
        var organizer = CreateOrganizer();
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer);
        Assert.IsNotNull(tournament);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, TournamentStatus.Cancelled);
        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        var service = CreateService();

        var (found, notification) = await service.GetTournament(tournament.Id, isAuthenticated: true);

        Assert.AreEqual(tournament, found);
        Assert.IsFalse(notification.HasErrors);
    }

    [TestMethod]
    public async Task Should_FilterByParsedStatus_When_StatusQueryValueIsValid()
    {
        _tournamentRepository.Setup(r => r.GetAllAsync(It.IsAny<TournamentFilter>())).ReturnsAsync([]);
        var service = CreateService();

        await service.GetTournaments(new GetTournamentsQuery(status: "Open"), isAuthenticated: false);

        _tournamentRepository.Verify(r => r.GetAllAsync(It.Is<TournamentFilter>(f =>
            f.Status == TournamentStatus.Open)), Times.Once);
    }

    private static UpdateTournamentRequest ValidUpdateRequest(Guid organizerId)
    {
        return new UpdateTournamentRequest("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            DateTime.Now.AddDays(10), DateTime.Now.AddDays(30), 32, organizerId);
    }

    [TestMethod]
    public async Task Should_RejectCapacityReduction_When_AcceptedEnrollmentsExceedNewCapacity()
    {
        var organizer = CreateOrganizer();
        var tournament = CreateTournament(organizer);
        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        _userRepository.Setup(r => r.GetByIdAsync(organizer.Id)).ReturnsAsync(organizer);
        _enrollmentRepository.Setup(r => r.CountAcceptedAsync(tournament.Id)).ReturnsAsync(5);
        var request = new UpdateTournamentRequest("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            tournament.StartDate, tournament.EndDate, 4, organizer.Id);

        var (updated, notification) = await CreateService().UpdateTournament(tournament.Id, request);

        Assert.IsNull(updated);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(16, tournament.Capacity);
        _tournamentRepository.Verify(r => r.UpdateAsync(It.IsAny<Tournament>()), Times.Never);
        Assert.AreEqual(1, _transactions.Executions);
    }

    [TestMethod]
    public async Task Should_ReturnNotFound_When_TournamentToUpdateDoesNotExist()
    {
        _tournamentRepository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Tournament?)null);
        var service = CreateService();

        var (tournament, notification) = await service.UpdateTournament(Guid.NewGuid(),
            ValidUpdateRequest(Guid.NewGuid()));

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        Assert.AreEqual("Tournament was not found.", notification.Errors.Single().Message);
    }

    private static Tournament CreateTournament(User organizer)
    {
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16,
            organizer);
        Assert.IsNotNull(tournament);
        return tournament;
    }

    [TestMethod]
    public async Task Should_ReturnError_When_OrganizerToAssignDoesNotExist()
    {
        var tournament = CreateTournament(CreateOrganizer());
        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        _userRepository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((User?)null);
        var service = CreateService();

        var (updated, notification) = await service.UpdateTournament(tournament.Id,
            ValidUpdateRequest(Guid.NewGuid()));

        Assert.IsNull(updated);
        Assert.AreEqual("Organizer must reference an existing user.", notification.Errors.Single().Message);
        _tournamentRepository.Verify(r => r.UpdateAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_UpdateAndPersistTournament_When_RequestIsValid()
    {
        var tournament = CreateTournament(CreateOrganizer());
        var newOrganizer = CreateOrganizer();
        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        _userRepository.Setup(r => r.GetByIdAsync(newOrganizer.Id)).ReturnsAsync(newOrganizer);
        var service = CreateService();

        var (updated, notification) = await service.UpdateTournament(tournament.Id,
            ValidUpdateRequest(newOrganizer.Id));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(updated);
        Assert.AreEqual("TORNEO1", updated.Code);
        Assert.AreEqual("Copa FarmeORT 2", updated.Name);
        Assert.AreEqual(32, updated.Capacity);
        Assert.AreEqual(newOrganizer.Id, updated.Organizer.Id);
        _tournamentRepository.Verify(r => r.UpdateAsync(tournament), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnDomainErrorsAndNotPersist_When_TournamentUpdateIsInvalid()
    {
        var organizer = CreateOrganizer();
        var tournament = CreateTournament(organizer);
        _tournamentRepository.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        _userRepository.Setup(r => r.GetByIdAsync(organizer.Id)).ReturnsAsync(organizer);
        var request = new UpdateTournamentRequest("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            DateTime.Now.AddDays(10), DateTime.Now.AddDays(30), 5, organizer.Id);
        var service = CreateService();

        var (updated, notification) = await service.UpdateTournament(tournament.Id, request);

        Assert.IsNull(updated);
        Assert.AreEqual("Capacity must be a power of two between 4 and 64.", notification.Errors.Single().Message);
        _tournamentRepository.Verify(r => r.UpdateAsync(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_PassRequiredSkillIdToRepositoryFilter_When_QueryHasRequiredSkillId()
    {
        var skillId = Guid.NewGuid();
        _tournamentRepository.Setup(r => r.GetAllAsync(It.IsAny<TournamentFilter>())).ReturnsAsync([]);
        var service = CreateService();

        await service.GetTournaments(new GetTournamentsQuery(requiredSkillId: skillId), isAuthenticated: false);

        _tournamentRepository.Verify(r => r.GetAllAsync(It.Is<TournamentFilter>(f =>
            f.RequiredSkillId == skillId)), Times.Once);
    }
}
