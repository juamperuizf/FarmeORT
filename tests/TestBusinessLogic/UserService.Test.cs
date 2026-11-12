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
public class UserServiceTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();
    private readonly Mock<ITournamentRepository> _tournamentRepository = new();
    private readonly Mock<IBattleRepository> _battleRepository = new();

    private static RegisterUserRequest ValidRequest()
    {
        return new RegisterUserRequest("Bruno", "Perez", "bruno@mail.com", "brunop",
            "StrongPassword#123", new DateOnly(2005, 3, 15));
    }

    private static RegisterUserRequest RequestWithPassword(string password)
    {
        return new RegisterUserRequest("Bruno", "Perez", "bruno@mail.com", "brunop",
            password, new DateOnly(2005, 3, 15));
    }

    private static CreateUserRequest ValidCreateRequest(string role = "Organizer")
    {
        return new CreateUserRequest("Bruno", "Perez", "bruno@mail.com", "brunop",
            "StrongPassword#123", new DateOnly(2005, 3, 15), role);
    }

    private static User CreateExistingUser(Role role = Role.Player, string nickname = "oldnick")
    {
        var (user, _) = User.Create("Old", "Surname", $"{nickname}@mail.com", nickname, "hashed-value",
            new DateOnly(1990, 1, 1), role);
        Assert.IsNotNull(user);
        typeof(User).GetProperty(nameof(User.Elo))!.SetValue(user, 1450);
        return user;
    }

    private static Tournament CreateTournament(User organizer)
    {
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, organizer, EloRule.StandardId);
        Assert.IsNotNull(tournament);
        return tournament;
    }

    private static void SetTournamentStatus(Tournament tournament, TournamentStatus status)
    {
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);
    }

    private static Enrollment CreateEnrollment(User player, Tournament tournament,
        EnrollmentStatus status = EnrollmentStatus.Accepted)
    {
        var (enrollment, _) = Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []);
        Assert.IsNotNull(enrollment);
        typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(enrollment, status);
        return enrollment;
    }

    private static Battle CreateBattleOf(User player)
    {
        var organizer = CreateExistingUser(Role.Organizer, "organizer");
        var tournament = CreateTournament(organizer);
        var opponents = new[] { "second", "third", "fourth" }
            .Select(nickname => CreateExistingUser(Role.Player, nickname)).ToList();
        var players = new List<User> { player };
        players.AddRange(opponents);
        var random = new Mock<IRandomPlayerSelector>();
        random.Setup(selector => selector.Select(It.IsAny<User>(), It.IsAny<User>()))
            .Returns((User first, User _) => first);
        var round = tournament.GenerateRound(players, new EloDescendingPairing(), random.Object).Round!;
        return round.Battles.Single(battle => battle.PlayerA.Id == player.Id || battle.PlayerB.Id == player.Id);
    }

    private static UpdateUserRequest ValidUpdateRequest(string role = "Player")
    {
        return new UpdateUserRequest("Bruno", "Perez", "bruno@mail.com", "brunop", new DateOnly(2005, 3, 15), role);
    }

    private UserService CreateService()
    {
        return new UserService(_userRepository.Object, _passwordHasher.Object, _enrollmentRepository.Object,
            _tournamentRepository.Object, _battleRepository.Object);
    }

    [TestMethod]
    public void Should_RegisterPlayerWithHashedPasswordAndInitialElo_When_DataIsValid()
    {
        _passwordHasher.Setup(h => h.Hash("StrongPassword#123")).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = service.RegisterUser(ValidRequest());

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(user);
        Assert.AreEqual(Role.Player, user.Role);
        Assert.AreEqual(1200, user.Elo);
        Assert.AreEqual("hashed-value", user.PasswordHash);
        _userRepository.Verify(r => r.Add(user), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnErrorsWithoutThrowing_When_EmailFormatIsInvalid()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();
        var request = new RegisterUserRequest("Bruno", "Perez", "bruno-mail.com", "brunop",
            "StrongPassword#123", new DateOnly(2005, 3, 15));

        var (user, notification) = service.RegisterUser(request);

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
        _userRepository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnErrorAndNotSave_When_EmailIsAlreadyRegistered()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        _userRepository.Setup(r => r.ExistsByEmail("bruno@mail.com")).Returns(true);
        var service = CreateService();

        var (user, notification) = service.RegisterUser(ValidRequest());

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        _userRepository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnErrorAndNotSave_When_NicknameIsAlreadyRegistered()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        _userRepository.Setup(r => r.ExistsByNickname("brunop")).Returns(true);
        var service = CreateService();

        var (user, notification) = service.RegisterUser(ValidRequest());

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        _userRepository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnError_When_PasswordIsShorterThanFifteenCharacters()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = service.RegisterUser(RequestWithPassword("Short1#"));

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_PasswordIsLongerThanTwentyFiveCharacters()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = service.RegisterUser(RequestWithPassword("StrongPassword#12345678900"));

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_PasswordHasNoUppercase()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = service.RegisterUser(RequestWithPassword("weakpassword#123"));

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_PasswordHasNoLowercase()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = service.RegisterUser(RequestWithPassword("WEAKPASSWORD#123"));

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_PasswordHasNoNumber()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = service.RegisterUser(RequestWithPassword("WeakPassword#Only"));

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_PasswordHasNoSymbol()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = service.RegisterUser(RequestWithPassword("WeakPassword1234"));

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_PasswordIsNull()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = service.RegisterUser(RequestWithPassword(null!));

        Assert.IsNull(user);
        Assert.HasCount(1, notification.Errors);
        Assert.AreEqual("La contraseña no puede ser nula ni vacía.", notification.Errors[0].Message);
        _userRepository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_NotHashPassword_When_PasswordIsMissing()
    {
        var service = CreateService();

        service.RegisterUser(RequestWithPassword(null!));

        _passwordHasher.Verify(h => h.Hash(It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnErrorsWithoutThrowing_When_AllFieldsAreMissing()
    {
        var service = CreateService();
        var request = new RegisterUserRequest(null!, null!, null!, null!, null!, default);

        var (user, notification) = service.RegisterUser(request);

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
        _userRepository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnUsersFromRepository_When_FiltersAreProvided()
    {
        var (user, _) = User.Create("Ana", "Gomez", "ana@mail.com", "ana", "hashed-value",
            new DateOnly(1990, 5, 20), Role.Player);
        _userRepository.Setup(r => r.GetAll(It.Is<UserFilter>(filter =>
            filter.Name == "an" && filter.LastName == "gom" && filter.Nickname == "ana"))).Returns([user!]);
        var service = CreateService();

        var users = service.GetUsers(new GetUsersQuery("an", "gom", "ana"));

        Assert.HasCount(1, users);
        Assert.AreSame(user, users[0]);
        _userRepository.VerifyAll();
    }

    [TestMethod]
    public void Should_FilterUsersByRole_When_RoleFilterIsProvided()
    {
        var (organizer, _) = User.Create("Ana", "Gomez", "ana@mail.com", "ana", "hashed-value",
            new DateOnly(1990, 5, 20), Role.Organizer);
        _userRepository.Setup(r => r.GetAll(It.Is<UserFilter>(filter =>
            filter.Role == Role.Organizer && filter.Name == null && filter.LastName == null
            && filter.Nickname == null))).Returns([organizer!]);
        var service = CreateService();

        var users = service.GetUsers(new GetUsersQuery(role: "Organizer"));

        Assert.HasCount(1, users);
        Assert.AreSame(organizer, users[0]);
        _userRepository.VerifyAll();
        _userRepository.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow("Hacker")]
    [DataRow("99")]
    public void Should_ReturnNoUsersWithoutQueryingRepository_When_RoleFilterIsNotAValidRole(string role)
    {
        var service = CreateService();

        var users = service.GetUsers(new GetUsersQuery(role: role));

        Assert.IsEmpty(users);
        _userRepository.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Should_ReturnUser_When_UserExists()
    {
        var (user, _) = User.Create("Ana", "Gomez", "ana@mail.com", "ana", "hashed-value",
            new DateOnly(1990, 5, 20), Role.Organizer);
        Assert.IsNotNull(user);
        _userRepository.Setup(r => r.GetById(user.Id)).Returns(user);
        var service = CreateService();

        var (found, notification) = service.GetUser(user.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreSame(user, found);
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_UserDoesNotExist()
    {
        var id = Guid.NewGuid();
        _userRepository.Setup(r => r.GetById(id)).Returns((User?)null);
        var service = CreateService();

        var (found, notification) = service.GetUser(id);

        Assert.IsNull(found);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        Assert.AreEqual("No se encontró el usuario.", notification.Errors.Single().Message);
    }

    [TestMethod]
    [DataRow("Player", Role.Player)]
    [DataRow("Organizer", Role.Organizer)]
    [DataRow("Administrator", Role.Administrator)]
    public void Should_CreateUserWithRequestedRoleAndHashedPassword_When_DataIsValid(string roleName, Role role)
    {
        _passwordHasher.Setup(h => h.Hash("StrongPassword#123")).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = service.CreateUser(ValidCreateRequest(roleName));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(user);
        Assert.AreEqual(role, user.Role);
        Assert.AreEqual(1200, user.Elo);
        Assert.AreEqual("Bruno", user.Name);
        Assert.AreEqual("Perez", user.Surname);
        Assert.AreEqual("bruno@mail.com", user.Email);
        Assert.AreEqual("brunop", user.Nickname);
        Assert.AreEqual(new DateOnly(2005, 3, 15), user.Birthday);
        Assert.AreEqual("hashed-value", user.PasswordHash);
        _userRepository.Verify(r => r.Add(user), Times.Once);
    }

    [TestMethod]
    [DataRow("Hacker")]
    [DataRow("")]
    [DataRow("7")]
    public void Should_ReturnValidationError_When_RoleIsNotValid(string role)
    {
        var service = CreateService();

        var (user, notification) = service.CreateUser(ValidCreateRequest(role));

        Assert.IsNull(user);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors.Single().Kind);
        Assert.AreEqual("El rol no es válido.", notification.Errors.Single().Message);
        _userRepository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
        _passwordHasher.Verify(h => h.Hash(It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnConflictWithoutHashing_When_EmailAndNicknameAreAlreadyRegistered()
    {
        _userRepository.Setup(r => r.ExistsByEmail("bruno@mail.com")).Returns(true);
        _userRepository.Setup(r => r.ExistsByNickname("brunop")).Returns(true);
        var service = CreateService();

        var (user, notification) = service.CreateUser(ValidCreateRequest());

        Assert.IsNull(user);
        Assert.HasCount(2, notification.Errors);
        Assert.IsTrue(notification.Errors.All(error => error.Kind == NotificationErrorKind.Conflict));
        _userRepository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
        _passwordHasher.Verify(h => h.Hash(It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnValidationErrorsWithoutSaving_When_CreatedUserDataIsInvalid()
    {
        var service = CreateService();

        var (user, notification) = service.CreateUser(new CreateUserRequest("Bruno", "Perez", "not-an-email",
            "brunop", "weak", new DateOnly(2005, 3, 15), "Organizer"));

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
        Assert.IsTrue(notification.Errors.All(error => error.Kind == NotificationErrorKind.Validation));
        _userRepository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
        _passwordHasher.Verify(h => h.Hash(It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public void Should_UpdateUserAndSaveOnce_When_DataIsValidAndRoleIsUnchanged()
    {
        var user = CreateExistingUser();
        var administratorId = Guid.NewGuid();
        _userRepository.Setup(r => r.GetById(user.Id)).Returns(user);
        var service = CreateService();

        var (updated, notification) = service.UpdateUser(administratorId, user.Id, ValidUpdateRequest());

        Assert.IsFalse(notification.HasErrors);
        Assert.AreSame(user, updated);
        Assert.AreEqual("Bruno", user.Name);
        Assert.AreEqual("Perez", user.Surname);
        Assert.AreEqual("bruno@mail.com", user.Email);
        Assert.AreEqual("brunop", user.Nickname);
        Assert.AreEqual(new DateOnly(2005, 3, 15), user.Birthday);
        Assert.AreEqual(Role.Player, user.Role);
        Assert.AreEqual(1450, user.Elo);
        Assert.AreEqual("hashed-value", user.PasswordHash);
        _userRepository.Verify(r => r.Update(user), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnForbiddenWithoutSaving_When_AdministratorUpdatesOwnUser()
    {
        var administrator = CreateExistingUser(Role.Administrator, "admin");
        _userRepository.Setup(r => r.GetById(administrator.Id)).Returns(administrator);
        var service = CreateService();

        var (updated, notification) = service.UpdateUser(administrator.Id, administrator.Id,
            ValidUpdateRequest("Administrator"));

        Assert.IsNull(updated);
        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors.Single().Kind);
        Assert.AreEqual("admin", administrator.Nickname);
        _userRepository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnNotFoundWithoutSaving_When_UserToUpdateDoesNotExist()
    {
        var id = Guid.NewGuid();
        _userRepository.Setup(r => r.GetById(id)).Returns((User?)null);
        var service = CreateService();

        var (updated, notification) = service.UpdateUser(Guid.NewGuid(), id, ValidUpdateRequest());

        Assert.IsNull(updated);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        Assert.AreEqual("No se encontró el usuario.", notification.Errors.Single().Message);
        _userRepository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    [DataRow("Hacker")]
    [DataRow("")]
    [DataRow("7")]
    public void Should_ReturnValidationErrorWithoutSaving_When_UpdatedRoleIsNotValid(string role)
    {
        var user = CreateExistingUser();
        _userRepository.Setup(r => r.GetById(user.Id)).Returns(user);
        var service = CreateService();

        var (updated, notification) = service.UpdateUser(Guid.NewGuid(), user.Id, ValidUpdateRequest(role));

        Assert.IsNull(updated);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors.Single().Kind);
        Assert.AreEqual("El rol no es válido.", notification.Errors.Single().Message);
        Assert.AreEqual("oldnick", user.Nickname);
        _userRepository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnConflictsWithoutSaving_When_EmailAndNicknameBelongToAnotherUser()
    {
        var user = CreateExistingUser();
        _userRepository.Setup(r => r.GetById(user.Id)).Returns(user);
        _userRepository.Setup(r => r.ExistsByEmail("bruno@mail.com", user.Id)).Returns(true);
        _userRepository.Setup(r => r.ExistsByNickname("brunop", user.Id)).Returns(true);
        var service = CreateService();

        var (updated, notification) = service.UpdateUser(Guid.NewGuid(), user.Id, ValidUpdateRequest());

        Assert.IsNull(updated);
        Assert.HasCount(2, notification.Errors);
        Assert.IsTrue(notification.Errors.All(error => error.Kind == NotificationErrorKind.Conflict));
        Assert.AreEqual("oldnick", user.Nickname);
        _userRepository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnValidationErrorsWithoutSaving_When_UpdatedUserDataIsInvalid()
    {
        var user = CreateExistingUser();
        _userRepository.Setup(r => r.GetById(user.Id)).Returns(user);
        var service = CreateService();

        var (updated, notification) = service.UpdateUser(Guid.NewGuid(), user.Id,
            new UpdateUserRequest("Bruno", "Perez", "not-an-email", "brunop", new DateOnly(2005, 3, 15), "Player"));

        Assert.IsNull(updated);
        Assert.IsTrue(notification.Errors.All(error => error.Kind == NotificationErrorKind.Validation));
        Assert.AreEqual("Old", user.Name);
        Assert.AreEqual("oldnick@mail.com", user.Email);
        _userRepository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    [DataRow(TournamentStatus.Open)]
    [DataRow(TournamentStatus.InProgress)]
    public void Should_ReturnConflictWithoutSaving_When_RoleChangesAndPlayerHasAcceptedEnrollmentInActiveTournament(
        TournamentStatus status)
    {
        var player = CreateExistingUser();
        var tournament = CreateTournament(CreateExistingUser(Role.Organizer, "organizer"));
        var enrollment = CreateEnrollment(player, tournament);
        SetTournamentStatus(tournament, status);
        _userRepository.Setup(r => r.GetById(player.Id)).Returns(player);
        _enrollmentRepository.Setup(r => r.GetByPlayerId(player.Id)).Returns([enrollment]);
        _tournamentRepository.Setup(r => r.GetByOrganizerId(player.Id)).Returns([]);
        var service = CreateService();

        var (updated, notification) = service.UpdateUser(Guid.NewGuid(), player.Id, ValidUpdateRequest("Organizer"));

        Assert.IsNull(updated);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(Role.Player, player.Role);
        Assert.AreEqual("oldnick", player.Nickname);
        _userRepository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    [DataRow(TournamentStatus.Open)]
    [DataRow(TournamentStatus.InProgress)]
    public void Should_ReturnConflictWithoutSaving_When_RoleChangesAndUserOrganizesActiveTournament(
        TournamentStatus status)
    {
        var organizer = CreateExistingUser(Role.Organizer, "organizer");
        var tournament = CreateTournament(organizer);
        SetTournamentStatus(tournament, status);
        _userRepository.Setup(r => r.GetById(organizer.Id)).Returns(organizer);
        _enrollmentRepository.Setup(r => r.GetByPlayerId(organizer.Id)).Returns([]);
        _tournamentRepository.Setup(r => r.GetByOrganizerId(organizer.Id)).Returns([tournament]);
        var service = CreateService();

        var (updated, notification) = service.UpdateUser(Guid.NewGuid(), organizer.Id, ValidUpdateRequest("Player"));

        Assert.IsNull(updated);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(Role.Organizer, organizer.Role);
        Assert.AreEqual("organizer", organizer.Nickname);
        _userRepository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_ChangeRoleKeepingElo_When_OnlyResolvedHistoryExists()
    {
        var user = CreateExistingUser();
        var organizer = CreateExistingUser(Role.Organizer, "organizer");
        var finished = CreateTournament(organizer);
        var cancelled = CreateTournament(organizer);
        var open = CreateTournament(organizer);
        var acceptedInFinished = CreateEnrollment(user, finished);
        var acceptedInCancelled = CreateEnrollment(user, cancelled);
        var eliminated = CreateEnrollment(user, open, EnrollmentStatus.Eliminated);
        var cancelledEnrollment = CreateEnrollment(user, open, EnrollmentStatus.Cancelled);
        SetTournamentStatus(finished, TournamentStatus.Finished);
        SetTournamentStatus(cancelled, TournamentStatus.Cancelled);
        _userRepository.Setup(r => r.GetById(user.Id)).Returns(user);
        _enrollmentRepository.Setup(r => r.GetByPlayerId(user.Id))
            .Returns([acceptedInFinished, acceptedInCancelled, eliminated, cancelledEnrollment]);
        _tournamentRepository.Setup(r => r.GetByOrganizerId(user.Id)).Returns([finished, cancelled]);
        var service = CreateService();

        var (updated, notification) = service.UpdateUser(Guid.NewGuid(), user.Id, ValidUpdateRequest("Organizer"));

        Assert.IsFalse(notification.HasErrors);
        Assert.AreSame(user, updated);
        Assert.AreEqual(Role.Organizer, user.Role);
        Assert.AreEqual(1450, user.Elo);
        _userRepository.Verify(r => r.Update(user), Times.Once);
    }

    [TestMethod]
    public void Should_UpdateWithoutCheckingCommitments_When_RoleIsUnchanged()
    {
        var player = CreateExistingUser();
        _userRepository.Setup(r => r.GetById(player.Id)).Returns(player);
        var service = CreateService();

        var (updated, notification) = service.UpdateUser(Guid.NewGuid(), player.Id, ValidUpdateRequest("Player"));

        Assert.IsFalse(notification.HasErrors);
        Assert.AreSame(player, updated);
        _enrollmentRepository.Verify(r => r.GetByPlayerId(It.IsAny<Guid>()), Times.Never);
        _tournamentRepository.Verify(r => r.GetByOrganizerId(It.IsAny<Guid>()), Times.Never);
        _userRepository.Verify(r => r.Update(player), Times.Once);
    }

    [TestMethod]
    public void Should_DeactivateUserAndSaveOnce_When_UserHasNoActiveCommitments()
    {
        var user = CreateExistingUser();
        var administratorId = Guid.NewGuid();
        _userRepository.Setup(r => r.GetById(user.Id)).Returns(user);
        _enrollmentRepository.Setup(r => r.GetByPlayerId(user.Id)).Returns([]);
        _tournamentRepository.Setup(r => r.GetByOrganizerId(user.Id)).Returns([]);
        _battleRepository.Setup(r => r.GetUnresolvedByPlayerId(user.Id)).Returns([]);
        var service = CreateService();

        var notification = service.DeleteUser(administratorId, user.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsFalse(user.IsActive);
        Assert.AreEqual("oldnick", user.Nickname);
        Assert.AreEqual("oldnick@mail.com", user.Email);
        Assert.AreEqual(1450, user.Elo);
        _userRepository.Verify(r => r.Update(user), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnForbiddenWithoutSaving_When_AdministratorDeletesOwnUser()
    {
        var administrator = CreateExistingUser(Role.Administrator, "admin");
        _userRepository.Setup(r => r.GetById(administrator.Id)).Returns(administrator);
        var service = CreateService();

        var notification = service.DeleteUser(administrator.Id, administrator.Id);

        Assert.AreEqual(NotificationErrorKind.Forbidden, notification.Errors.Single().Kind);
        Assert.IsTrue(administrator.IsActive);
        _userRepository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnNotFoundWithoutSaving_When_UserToDeleteDoesNotExist()
    {
        var id = Guid.NewGuid();
        _userRepository.Setup(r => r.GetById(id)).Returns((User?)null);
        var service = CreateService();

        var notification = service.DeleteUser(Guid.NewGuid(), id);

        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        Assert.AreEqual("No se encontró el usuario.", notification.Errors.Single().Message);
        _userRepository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    [DataRow(TournamentStatus.Open)]
    [DataRow(TournamentStatus.InProgress)]
    public void Should_ReturnConflictWithoutSaving_When_DeletedPlayerHasAcceptedEnrollmentInActiveTournament(
        TournamentStatus status)
    {
        var player = CreateExistingUser();
        var tournament = CreateTournament(CreateExistingUser(Role.Organizer, "organizer"));
        var enrollment = CreateEnrollment(player, tournament);
        SetTournamentStatus(tournament, status);
        _userRepository.Setup(r => r.GetById(player.Id)).Returns(player);
        _enrollmentRepository.Setup(r => r.GetByPlayerId(player.Id)).Returns([enrollment]);
        _tournamentRepository.Setup(r => r.GetByOrganizerId(player.Id)).Returns([]);
        _battleRepository.Setup(r => r.GetUnresolvedByPlayerId(player.Id)).Returns([]);
        var service = CreateService();

        var notification = service.DeleteUser(Guid.NewGuid(), player.Id);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.IsTrue(player.IsActive);
        _userRepository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnConflictWithoutSaving_When_DeletedPlayerHasUnresolvedBattle()
    {
        var player = CreateExistingUser();
        var battle = CreateBattleOf(player);
        _userRepository.Setup(r => r.GetById(player.Id)).Returns(player);
        _enrollmentRepository.Setup(r => r.GetByPlayerId(player.Id)).Returns([]);
        _tournamentRepository.Setup(r => r.GetByOrganizerId(player.Id)).Returns([]);
        _battleRepository.Setup(r => r.GetUnresolvedByPlayerId(player.Id)).Returns([battle]);
        var service = CreateService();

        var notification = service.DeleteUser(Guid.NewGuid(), player.Id);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.IsTrue(player.IsActive);
        _userRepository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnConflictWithoutSaving_When_DeletedUserOrganizesActiveTournament()
    {
        var organizer = CreateExistingUser(Role.Organizer, "organizer");
        var tournament = CreateTournament(organizer);
        _userRepository.Setup(r => r.GetById(organizer.Id)).Returns(organizer);
        _enrollmentRepository.Setup(r => r.GetByPlayerId(organizer.Id)).Returns([]);
        _tournamentRepository.Setup(r => r.GetByOrganizerId(organizer.Id)).Returns([tournament]);
        _battleRepository.Setup(r => r.GetUnresolvedByPlayerId(organizer.Id)).Returns([]);
        var service = CreateService();

        var notification = service.DeleteUser(Guid.NewGuid(), organizer.Id);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.IsTrue(organizer.IsActive);
        _userRepository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Should_DeactivateUser_When_OnlyResolvedHistoryExists()
    {
        var user = CreateExistingUser();
        var organizer = CreateExistingUser(Role.Organizer, "organizer");
        var finished = CreateTournament(organizer);
        var cancelled = CreateTournament(organizer);
        var open = CreateTournament(organizer);
        var acceptedInFinished = CreateEnrollment(user, finished);
        var acceptedInCancelled = CreateEnrollment(user, cancelled);
        var eliminated = CreateEnrollment(user, open, EnrollmentStatus.Eliminated);
        var cancelledEnrollment = CreateEnrollment(user, open, EnrollmentStatus.Cancelled);
        SetTournamentStatus(finished, TournamentStatus.Finished);
        SetTournamentStatus(cancelled, TournamentStatus.Cancelled);
        _userRepository.Setup(r => r.GetById(user.Id)).Returns(user);
        _enrollmentRepository.Setup(r => r.GetByPlayerId(user.Id))
            .Returns([acceptedInFinished, acceptedInCancelled, eliminated, cancelledEnrollment]);
        _tournamentRepository.Setup(r => r.GetByOrganizerId(user.Id)).Returns([finished, cancelled]);
        _battleRepository.Setup(r => r.GetUnresolvedByPlayerId(user.Id)).Returns([]);
        var service = CreateService();

        var notification = service.DeleteUser(Guid.NewGuid(), user.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsFalse(user.IsActive);
        _userRepository.Verify(r => r.Update(user), Times.Once);
    }

    [TestMethod]
    public void Should_ReportEveryActiveCommitment_When_DeletedUserHasSeveral()
    {
        var player = CreateExistingUser();
        var battle = CreateBattleOf(player);
        var tournament = CreateTournament(CreateExistingUser(Role.Organizer, "organizer"));
        var enrollment = CreateEnrollment(player, tournament);
        _userRepository.Setup(r => r.GetById(player.Id)).Returns(player);
        _enrollmentRepository.Setup(r => r.GetByPlayerId(player.Id)).Returns([enrollment]);
        _tournamentRepository.Setup(r => r.GetByOrganizerId(player.Id)).Returns([]);
        _battleRepository.Setup(r => r.GetUnresolvedByPlayerId(player.Id)).Returns([battle]);
        var service = CreateService();

        var notification = service.DeleteUser(Guid.NewGuid(), player.Id);

        Assert.HasCount(2, notification.Errors);
        Assert.IsTrue(notification.Errors.All(error => error.Kind == NotificationErrorKind.Conflict));
        _userRepository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }
}
