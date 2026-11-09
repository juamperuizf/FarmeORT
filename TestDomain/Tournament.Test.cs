using Domain.Battles;
using Domain.Entities;
using Domain.Enums;
using Domain.Matchmaking;
using Domain.Shared.Validation;
using Moq;

namespace TestDomain;

[TestClass]
public class TournamentTest
{
    private static User CreateOrganizer()
    {
        var (organizer, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag",
            "hashedPassword", new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(organizer);
        return organizer;
    }

    private static (DateTime Start, DateTime End) ValidDates()
    {
        return (DateTime.Now.AddDays(7), DateTime.Now.AddDays(21));
    }

    [TestMethod]
    public void Should_CreateTournamentAsOpen_When_TournamentIsCreated()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(tournament);
        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
        Assert.AreEqual(16, tournament.Capacity);
        Assert.AreEqual(organizer, tournament.Organizer);
    }

    [TestMethod]
    public void Should_CreateTournament_When_StartDateIsToday()
    {
        var organizer = CreateOrganizer();

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", DateTime.Now.Date, DateTime.Now.AddDays(14), 16, organizer);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(tournament);
    }

    [TestMethod]
    public void Should_GenerateDifferentIds_When_TwoTournamentsAreCreated()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament1, _) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);
        var (tournament2, _) = Tournament.Create("TORNEO2", "Copa FarmeORT dos",
            "Otro torneo de prueba con descripcion valida", start, end, 16, organizer);

        Assert.IsNotNull(tournament1);
        Assert.IsNotNull(tournament2);
        Assert.AreNotEqual(tournament1.Id, tournament2.Id);
    }

    [TestMethod]
    public void Should_ReturnOnlyEmptyError_When_CodeIsEmpty()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create(string.Empty, "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);

        Assert.IsNull(tournament);
        Assert.AreEqual(1, notification.Errors.Count);
        Assert.AreEqual("Code can't be null or empty.", notification.Errors[0].Message);
    }

    [TestMethod]
    public void Should_ReturnError_When_CodeIsShorterThanFiveCharacters()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("AB", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_CodeIsLongerThanTwentyCharacters()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("TORNEO123456789012345", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_CodeIsNotAlphanumeric()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("TORNEO 1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_NameIsShorterThanFiveCharacters()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_DescriptionIsShorterThanTwentyCharacters()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa FarmeORT", "muy corta",
            start, end, 16, organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_StartDateIsBeforeToday()
    {
        var organizer = CreateOrganizer();

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", DateTime.Now.AddDays(-1), DateTime.Now.AddDays(21), 16,
            organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_EndDateIsNotAfterStartDate()
    {
        var organizer = CreateOrganizer();
        var start = DateTime.Now.AddDays(7);

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, start, 16, organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    [DataRow(3)]
    [DataRow(15)]
    [DataRow(2)]
    [DataRow(128)]
    public void Should_ReturnError_When_CapacityIsNotAValidPowerOfTwoBetweenFourAndSixtyFour(int capacity)
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, capacity, organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_OrganizerDoesNotHaveOrganizerRole()
    {
        var (player, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(player);
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, player);

        Assert.IsNull(tournament);
        Assert.AreEqual(1, notification.Errors.Count);
        Assert.AreEqual("Organizer must have the Organizer role.", notification.Errors[0].Message);
    }

    [TestMethod]
    public void Should_AccumulateAllErrors_When_MultipleFieldsAreInvalid()
    {
        var (player, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(player);
        var invalidDate = DateTime.Now.AddDays(-1);

        var (tournament, notification) = Tournament.Create("AB", "Copa", "corta",
            invalidDate, invalidDate, 3, player);

        Assert.IsNull(tournament);
        Assert.AreEqual(7, notification.Errors.Count);
    }

    [TestMethod]
    public void Should_CreateInstanceWithDefaultValues_When_PrivateConstructorIsInvokedByEfCore()
    {
        var tournament = (Tournament)Activator.CreateInstance(typeof(Tournament), nonPublic: true)!;

        Assert.AreEqual(Guid.Empty, tournament.Id);
        Assert.AreEqual(string.Empty, tournament.Code);
    }

    private static Tournament CreateOpenTournament(User organizer)
    {
        var (start, end) = ValidDates();
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);
        Assert.IsNotNull(tournament);
        return tournament;
    }

    [TestMethod]
    public void Should_UpdateFieldsAndKeepCodeAndStatus_When_TournamentIsOpen()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        var newOrganizer = CreateOrganizer();
        var start = DateTime.Now.AddDays(10);
        var end = DateTime.Now.AddDays(30);

        var notification = tournament.Update("Copa FarmeORT 2", "Descripcion actualizada del torneo valida", start,
            end, 32, newOrganizer, 0);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual("Copa FarmeORT 2", tournament.Name);
        Assert.AreEqual("Descripcion actualizada del torneo valida", tournament.Description);
        Assert.AreEqual(start, tournament.StartDate);
        Assert.AreEqual(end, tournament.EndDate);
        Assert.AreEqual(32, tournament.Capacity);
        Assert.AreEqual(newOrganizer, tournament.Organizer);
        Assert.AreEqual("TORNEO1", tournament.Code);
        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
    }

    [TestMethod]
    [DataRow(TournamentStatus.InProgress)]
    [DataRow(TournamentStatus.Finished)]
    [DataRow(TournamentStatus.Cancelled)]
    public void Should_ReturnConflictAndKeepData_When_TournamentIsNotOpen(TournamentStatus status)
    {
        var organizer = CreateOrganizer();
        var tournament = CreateOpenTournament(organizer);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);

        var notification = tournament.Update("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            DateTime.Now.AddDays(10), DateTime.Now.AddDays(30), 32, CreateOrganizer(), 0);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual("Only an open tournament can be modified.", notification.Errors.Single().Message);
        Assert.AreEqual("Copa FarmeORT", tournament.Name);
        Assert.AreEqual(16, tournament.Capacity);
        Assert.AreEqual(organizer, tournament.Organizer);
    }

    private static Notification UpdateWith(Tournament tournament, string name = "Copa FarmeORT 2",
        string description = "Descripcion actualizada del torneo valida", DateTime? startDate = null,
        DateTime? endDate = null, int capacity = 32, User? organizer = null)
    {
        return tournament.Update(name, description, startDate ?? DateTime.Now.AddDays(10),
            endDate ?? DateTime.Now.AddDays(30), capacity, organizer ?? CreateOrganizer(), 0);
    }

    [TestMethod]
    [DataRow(5, true)]
    [DataRow(4, false)]
    public void Should_ValidateCapacityAgainstAcceptedCount_When_TournamentIsUpdated(int acceptedCount, bool fails)
    {
        var organizer = CreateOrganizer();
        var tournament = CreateOpenTournament(organizer);

        var notification = tournament.Update("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            tournament.StartDate, tournament.EndDate, 4, organizer, acceptedCount);

        Assert.AreEqual(fails, notification.HasErrors);
        Assert.AreEqual(fails ? 16 : 4, tournament.Capacity);
        Assert.AreEqual(fails ? "Copa FarmeORT" : "Copa FarmeORT 2", tournament.Name);
        if(fails)
        {
            Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        }
    }

    [TestMethod]
    public void Should_ReturnErrorAndKeepData_When_UpdatedNameIsTooShort()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());

        var notification = UpdateWith(tournament, name: "Copa");

        Assert.AreEqual("Name needs to be between 5 and 60 characters.", notification.Errors.Single().Message);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors.Single().Kind);
        Assert.AreEqual("Copa FarmeORT", tournament.Name);
        Assert.AreEqual(16, tournament.Capacity);
    }

    [TestMethod]
    public void Should_ReturnError_When_UpdatedDescriptionIsTooShort()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());

        var notification = UpdateWith(tournament, description: "Corta");

        Assert.AreEqual("Description needs to be between 20 and 500 characters.",
            notification.Errors.Single().Message);
    }

    [TestMethod]
    public void Should_ReturnError_When_UpdatedEndDateIsNotAfterStartDate()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        var start = DateTime.Now.AddDays(10);

        var notification = UpdateWith(tournament, startDate: start, endDate: start);

        Assert.AreEqual("End date must be after start date.", notification.Errors.Single().Message);
    }

    [TestMethod]
    [DataRow(2)]
    [DataRow(5)]
    [DataRow(128)]
    public void Should_ReturnError_When_UpdatedCapacityIsInvalid(int capacity)
    {
        var tournament = CreateOpenTournament(CreateOrganizer());

        var notification = UpdateWith(tournament, capacity: capacity);

        Assert.AreEqual("Capacity must be a power of two between 4 and 64.", notification.Errors.Single().Message);
    }

    [TestMethod]
    public void Should_ReturnError_When_UpdatedOrganizerIsNotOrganizerRole()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        var (player, _) = User.Create("Bruno", "Rosa", "bruno@mail.com", "brunor",
            "hashedPassword", new DateOnly(2000, 1, 1), Role.Player);
        Assert.IsNotNull(player);

        var notification = UpdateWith(tournament, organizer: player);

        Assert.AreEqual("Organizer must have the Organizer role.", notification.Errors.Single().Message);
    }

    [TestMethod]
    public void Should_UpdateTournament_When_UpdatedStartDateIsInThePast()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        var start = DateTime.Now.AddDays(-2);

        var notification = UpdateWith(tournament, startDate: start, endDate: DateTime.Now.AddDays(30));

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(start, tournament.StartDate);
    }

    private static Skill CreateRequiredCandidate(string code = "SIXSEVEN")
    {
        var (skill, _) = Skill.Create(code, "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        return skill;
    }

    [TestMethod]
    public void Should_AddRequiredSkill_When_TournamentIsOpenAndSkillIsActive()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        var skill = CreateRequiredCandidate();

        var notification = tournament.AddRequiredSkill(skill, []);

        Assert.IsFalse(notification.HasErrors);
        CollectionAssert.AreEqual(new[] { skill }, tournament.RequiredSkills.ToArray());
    }

    [TestMethod]
    public void Should_ReturnConflictAndNotAdd_When_SkillIsInactive()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        var skill = CreateRequiredCandidate();
        skill.Deactivate();

        var notification = tournament.AddRequiredSkill(skill, []);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual("Skill is inactive and cannot be required.", notification.Errors.Single().Message);
        Assert.IsEmpty(tournament.RequiredSkills);
    }

    [TestMethod]
    [DataRow(TournamentStatus.InProgress)]
    [DataRow(TournamentStatus.Finished)]
    [DataRow(TournamentStatus.Cancelled)]
    public void Should_ReturnConflictAndNotAdd_When_TournamentIsNotOpenOnAddRequiredSkill(TournamentStatus status)
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);

        var notification = tournament.AddRequiredSkill(CreateRequiredCandidate(), []);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual("Required skills can only be modified while the tournament is open.",
            notification.Errors.Single().Message);
        Assert.IsEmpty(tournament.RequiredSkills);
    }

    [TestMethod]
    public void Should_ReturnConflictAndNotAdd_When_SkillIsAlreadyRequired()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        var skill = CreateRequiredCandidate();
        tournament.AddRequiredSkill(skill, []);

        var notification = tournament.AddRequiredSkill(skill, []);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual("Skill is already required by the tournament.", notification.Errors.Single().Message);
        Assert.HasCount(1, tournament.RequiredSkills);
    }

    [TestMethod]
    public void Should_ReturnConflictAndNotAdd_When_TournamentAlreadyHasTwoRequiredSkills()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        tournament.AddRequiredSkill(CreateRequiredCandidate("SKILLONE"), []);
        tournament.AddRequiredSkill(CreateRequiredCandidate("SKILLTWO"), []);

        var notification = tournament.AddRequiredSkill(CreateRequiredCandidate("SKILLTHREE"), []);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual("A tournament can have at most 2 required skills.", notification.Errors.Single().Message);
        Assert.HasCount(2, tournament.RequiredSkills);
    }

    [TestMethod]
    public void Should_ReturnOneConflictPerPlayer_When_AcceptedPlayersLackTheSkill()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        var (first, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop", "hashedPassword",
            new DateOnly(2005, 3, 15), Role.Player);
        var (second, _) = User.Create("Carla", "Lopez", "carla@mail.com", "carlal", "hashedPassword",
            new DateOnly(2004, 5, 20), Role.Player);
        Assert.IsNotNull(first);
        Assert.IsNotNull(second);

        var notification = tournament.AddRequiredSkill(CreateRequiredCandidate(), [first, second]);

        CollectionAssert.AreEqual(
            new[]
            {
                "Player 'brunop' does not have the skill declared.",
                "Player 'carlal' does not have the skill declared.",
            },
            notification.Errors.Select(error => error.Message).ToArray());
        Assert.IsTrue(notification.Errors.All(error => error.Kind == NotificationErrorKind.Conflict));
        Assert.IsEmpty(tournament.RequiredSkills);
    }

    [TestMethod]
    public void Should_RemoveRequiredSkill_When_TournamentIsOpenAndSkillIsRequired()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        var skill = CreateRequiredCandidate();
        tournament.AddRequiredSkill(skill, []);

        var notification = tournament.RemoveRequiredSkill(skill.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsEmpty(tournament.RequiredSkills);
    }

    [TestMethod]
    [DataRow(TournamentStatus.InProgress)]
    [DataRow(TournamentStatus.Finished)]
    [DataRow(TournamentStatus.Cancelled)]
    public void Should_ReturnConflictAndKeepSkill_When_TournamentIsNotOpenOnRemoveRequiredSkill(
        TournamentStatus status)
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        var skill = CreateRequiredCandidate();
        tournament.AddRequiredSkill(skill, []);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);

        var notification = tournament.RemoveRequiredSkill(skill.Id);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.HasCount(1, tournament.RequiredSkills);
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_SkillIsNotRequiredOnRemove()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());

        var notification = tournament.RemoveRequiredSkill(Guid.NewGuid());

        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors.Single().Kind);
        Assert.AreEqual("Skill is not a required skill of the tournament.", notification.Errors.Single().Message);
    }

    private static Enrollment CreateAcceptedEnrollment(Tournament tournament, string nickname)
    {
        var (player, _) = User.Create("Luis", "Perez", $"{nickname}@mail.com", nickname,
            "hashedPassword", new DateOnly(2000, 1, 1), Role.Player);
        Assert.IsNotNull(player);
        var (enrollment, _) = Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []);
        Assert.IsNotNull(enrollment);
        return enrollment;
    }

    [TestMethod]
    public void Should_CountOnlyAcceptedEnrollments_When_TournamentHasMixedEnrollments()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        CreateAcceptedEnrollment(tournament, "luisp");
        var cancelled = CreateAcceptedEnrollment(tournament, "anap");
        CreateAcceptedEnrollment(tournament, "marap");
        Assert.IsFalse(cancelled.Cancel().HasErrors);

        Assert.AreEqual(2, tournament.AcceptedEnrollmentsCount);
    }

    [TestMethod]
    public void Should_CancelAcceptedEnrollments_When_TournamentIsCancelled()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        var first = CreateAcceptedEnrollment(tournament, "luisp");
        var second = CreateAcceptedEnrollment(tournament, "anap");

        var notification = tournament.Cancel([first, second]);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(TournamentStatus.Cancelled, tournament.Status);
        Assert.AreEqual(EnrollmentStatus.Cancelled, first.Status);
        Assert.AreEqual(EnrollmentStatus.Cancelled, second.Status);
    }

    [TestMethod]
    [DataRow(EnrollmentStatus.Eliminated)]
    [DataRow(EnrollmentStatus.Cancelled)]
    public void Should_NotChangeNonAcceptedEnrollments_When_TournamentIsCancelled(EnrollmentStatus status)
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        var enrollment = CreateAcceptedEnrollment(tournament, "luisp");
        typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(enrollment, status);

        var notification = tournament.Cancel([enrollment]);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(status, enrollment.Status);
    }

    [TestMethod]
    [DataRow(TournamentStatus.Open)]
    [DataRow(TournamentStatus.InProgress)]
    public void Should_CancelTournament_When_StatusIsOpenOrInProgress(TournamentStatus status)
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);

        var notification = tournament.Cancel([]);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(TournamentStatus.Cancelled, tournament.Status);
    }

    [TestMethod]
    [DataRow(TournamentStatus.Finished)]
    [DataRow(TournamentStatus.Cancelled)]
    public void Should_ReturnConflictAndKeepEverything_When_TournamentCannotBeCancelled(TournamentStatus status)
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        var enrollment = CreateAcceptedEnrollment(tournament, "luisp");
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);

        var notification = tournament.Cancel([enrollment]);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual("Only an open, in progress or suspended tournament can be cancelled.",
            notification.Errors.Single().Message);
        Assert.AreEqual(status, tournament.Status);
        Assert.AreEqual(EnrollmentStatus.Accepted, enrollment.Status);
    }

    [TestMethod]
    [DataRow(TournamentStatus.Open)]
    [DataRow(TournamentStatus.InProgress)]
    public void Should_ReportActiveOrganizerCommitment_When_TournamentIsActive(TournamentStatus status)
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);

        var notification = tournament.ValidateActiveOrganizerCommitment();

        Assert.AreEqual(Domain.Shared.Validation.NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(status, tournament.Status);
    }

    [TestMethod]
    [DataRow(TournamentStatus.Finished)]
    [DataRow(TournamentStatus.Cancelled)]
    public void Should_ReportNoOrganizerCommitment_When_TournamentIsClosed(TournamentStatus status)
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);

        var notification = tournament.ValidateActiveOrganizerCommitment();

        Assert.IsFalse(notification.HasErrors);
    }

    private static (Tournament Tournament, IReadOnlyList<Enrollment> Enrollments) CreateInProgressTournament()
    {
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, CreateOrganizer());
        Assert.IsNotNull(tournament);
        var enrollments = Enumerable.Range(1, 4)
            .Select(number => CreateAcceptedEnrollment(tournament, $"player{number}")).ToList();
        var randomPlayerSelector = new Mock<IRandomPlayerSelector>();
        randomPlayerSelector.Setup(random => random.Select(It.IsAny<User>(), It.IsAny<User>()))
            .Returns((User first, User _) => first);
        tournament.GenerateRound(enrollments.Select(enrollment => enrollment.Player).ToList(),
            new EloDescendingPairing(), randomPlayerSelector.Object);
        return (tournament, enrollments);
    }

    private static void SetBattleStatus(Battle battle, BattleStatus status)
    {
        typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, status);
    }

    [TestMethod]
    public void Should_FinishAndRegisterChampion_When_OneAcceptedPlayerRemainsAndBattlesAreResolved()
    {
        var (tournament, enrollments) = CreateInProgressTournament();
        foreach(var battle in tournament.Rounds.SelectMany(round => round.Battles))
        {
            SetBattleStatus(battle, BattleStatus.Finished);
        }

        var notification = tournament.Finish([enrollments[0]]);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(TournamentStatus.Finished, tournament.Status);
        Assert.AreSame(enrollments[0].Player, tournament.Champion);
        Assert.AreEqual(EnrollmentStatus.Accepted, enrollments[0].Status);
    }

    [TestMethod]
    [DataRow(TournamentStatus.Open)]
    [DataRow(TournamentStatus.Finished)]
    [DataRow(TournamentStatus.Cancelled)]
    public void Should_ReturnConflictAndKeepState_When_TournamentIsNotInProgress(TournamentStatus status)
    {
        var (tournament, enrollments) = CreateInProgressTournament();
        foreach(var battle in tournament.Rounds.SelectMany(round => round.Battles))
        {
            SetBattleStatus(battle, BattleStatus.Finished);
        }

        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);

        var notification = tournament.Finish([enrollments[0]]);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual("Only a tournament in progress can be finished.", notification.Errors.Single().Message);
        Assert.AreEqual(status, tournament.Status);
        Assert.IsNull(tournament.Champion);
    }

    [TestMethod]
    [DataRow(BattleStatus.Pending)]
    [DataRow(BattleStatus.Arbitration)]
    public void Should_ReturnConflictAndKeepState_When_UnresolvedBattlesRemain(BattleStatus unresolvedStatus)
    {
        var (tournament, enrollments) = CreateInProgressTournament();
        var battles = tournament.Rounds.SelectMany(round => round.Battles).ToList();
        SetBattleStatus(battles[0], BattleStatus.Finished);
        SetBattleStatus(battles[1], unresolvedStatus);

        var notification = tournament.Finish([enrollments[0]]);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual("All battles must be resolved before finishing the tournament.",
            notification.Errors.Single().Message);
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        Assert.IsNull(tournament.Champion);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(2)]
    [DataRow(3)]
    public void Should_ReturnConflictAndKeepState_When_NotExactlyOneAcceptedPlayerRemains(int acceptedCount)
    {
        var (tournament, enrollments) = CreateInProgressTournament();
        foreach(var battle in tournament.Rounds.SelectMany(round => round.Battles))
        {
            SetBattleStatus(battle, BattleStatus.Finished);
        }

        var notification = tournament.Finish(enrollments.Take(acceptedCount).ToList());

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual("Exactly one non-eliminated player must remain to finish the tournament.",
            notification.Errors.Single().Message);
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        Assert.IsNull(tournament.Champion);
    }

    [TestMethod]
    public void Should_ReportEveryConflict_When_BattlesAreUnresolvedAndSeveralPlayersRemain()
    {
        var (tournament, enrollments) = CreateInProgressTournament();

        var notification = tournament.Finish(enrollments);

        Assert.HasCount(2, notification.Errors);
        Assert.IsTrue(notification.Errors.All(error => error.Kind == NotificationErrorKind.Conflict));
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        Assert.IsNull(tournament.Champion);
    }

    [TestMethod]
    public void Should_AssignStandardEloRule_When_TournamentIsCreatedWithoutRule()
    {
        var (start, end) = ValidDates();

        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, CreateOrganizer());

        Assert.IsNotNull(tournament);
        Assert.AreEqual(EloRule.StandardId, tournament.EloRuleId);
    }

    [TestMethod]
    public void Should_AssignGivenEloRule_When_TournamentIsCreatedWithRule()
    {
        var (start, end) = ValidDates();
        var ruleId = Guid.NewGuid();

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, CreateOrganizer(), ruleId);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(tournament);
        Assert.AreEqual(ruleId, tournament.EloRuleId);
    }

    [TestMethod]
    public void Should_ChangeEloRule_When_OpenTournamentIsUpdatedWithAnotherRule()
    {
        var organizer = CreateOrganizer();
        var tournament = CreateOpenTournament(organizer);
        var ruleId = Guid.NewGuid();

        var notification = tournament.Update("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            DateTime.Now.AddDays(10), DateTime.Now.AddDays(30), 32, organizer, 0, ruleId);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(ruleId, tournament.EloRuleId);
    }

    [TestMethod]
    public void Should_KeepEloRule_When_UpdateDoesNotGiveOne()
    {
        var organizer = CreateOrganizer();
        var tournament = CreateOpenTournament(organizer);

        var notification = UpdateWith(tournament, organizer: organizer);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(EloRule.StandardId, tournament.EloRuleId);
    }

    [TestMethod]
    public void Should_KeepEloRule_When_TournamentIsNotOpen()
    {
        var organizer = CreateOrganizer();
        var tournament = CreateOpenTournament(organizer);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, TournamentStatus.InProgress);

        var notification = tournament.Update("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            DateTime.Now.AddDays(10), DateTime.Now.AddDays(30), 32, organizer, 0, Guid.NewGuid());

        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(EloRule.StandardId, tournament.EloRuleId);
    }

    [TestMethod]
    public void Should_RejectEmptyEloRuleId_When_TournamentIsCreatedOrUpdated()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();
        var (created, createNotification) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer, Guid.Empty);
        var tournament = CreateOpenTournament(organizer);

        var updateNotification = tournament.Update("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            DateTime.Now.AddDays(10), DateTime.Now.AddDays(30), 32, organizer, 0, Guid.Empty);

        Assert.IsNull(created);
        CollectionAssert.AreEqual(new[] { "Elo rule is required." },
            createNotification.Errors.Select(error => error.Message).ToArray());
        CollectionAssert.AreEqual(new[] { "Elo rule is required." },
            updateNotification.Errors.Select(error => error.Message).ToArray());
        Assert.AreEqual(EloRule.StandardId, tournament.EloRuleId);
    }

    private const string ValidSuspensionReason = "Corte de luz en el estadio";

    [TestMethod]
    [DataRow(TournamentStatus.Open)]
    [DataRow(TournamentStatus.Finished)]
    [DataRow(TournamentStatus.Cancelled)]
    [DataRow(TournamentStatus.Suspended)]
    public void Should_ReturnConflictAndKeepStatus_When_TournamentToSuspendIsNotInProgress(TournamentStatus status)
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);

        var notification = tournament.Suspend(ValidSuspensionReason);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual("Only a tournament in progress can be suspended.", notification.Errors.Single().Message);
        Assert.AreEqual(status, tournament.Status);
        Assert.IsNull(tournament.SuspensionReason);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public void Should_RejectSuspensionAndKeepInProgress_When_ReasonIsNullOrEmpty(string? reason)
    {
        var (tournament, _) = CreateInProgressTournament();

        var notification = tournament.Suspend(reason);

        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors.Single().Kind);
        Assert.AreEqual("Suspension reason can't be null or empty.", notification.Errors.Single().Message);
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        Assert.IsNull(tournament.SuspensionReason);
    }

    [TestMethod]
    [DataRow(9)]
    [DataRow(201)]
    public void Should_RejectSuspensionAndKeepInProgress_When_ReasonLengthIsOutOfRange(int length)
    {
        var (tournament, _) = CreateInProgressTournament();

        var notification = tournament.Suspend(new string('a', length));

        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors.Single().Kind);
        Assert.AreEqual("Suspension reason needs to be between 10 and 200 characters.",
            notification.Errors.Single().Message);
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        Assert.IsNull(tournament.SuspensionReason);
    }

    [TestMethod]
    public void Should_SuspendWithTrimmedReason_When_ReasonHasSurroundingSpaces()
    {
        var (tournament, _) = CreateInProgressTournament();

        var notification = tournament.Suspend($"   {ValidSuspensionReason}   ");

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(TournamentStatus.Suspended, tournament.Status);
        Assert.AreEqual(ValidSuspensionReason, tournament.SuspensionReason);
    }

    [TestMethod]
    [DataRow(10)]
    [DataRow(200)]
    public void Should_SuspendTournament_When_ReasonLengthIsAtTheLimits(int length)
    {
        var (tournament, _) = CreateInProgressTournament();
        var reason = new string('a', length);

        var notification = tournament.Suspend(reason);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(TournamentStatus.Suspended, tournament.Status);
        Assert.AreEqual(reason, tournament.SuspensionReason);
    }

    [TestMethod]
    [DataRow(TournamentStatus.Open)]
    [DataRow(TournamentStatus.InProgress)]
    [DataRow(TournamentStatus.Finished)]
    [DataRow(TournamentStatus.Cancelled)]
    public void Should_ReturnConflictAndKeepStatus_When_TournamentToResumeIsNotSuspended(TournamentStatus status)
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);

        var notification = tournament.Resume();

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual("Only a suspended tournament can be resumed.", notification.Errors.Single().Message);
        Assert.AreEqual(status, tournament.Status);
    }

    [TestMethod]
    public void Should_CancelTournamentEnrollmentsAndUnresolvedBattles_When_TournamentIsSuspended()
    {
        var (tournament, enrollments) = CreateInProgressTournament();
        SetBattleStatus(tournament.Rounds[0].Battles[0], BattleStatus.Finished);
        Assert.IsFalse(tournament.Suspend(ValidSuspensionReason).HasErrors);

        var notification = tournament.Cancel(enrollments);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(TournamentStatus.Cancelled, tournament.Status);
        Assert.IsNull(tournament.SuspensionReason);
        Assert.IsTrue(enrollments.All(enrollment => enrollment.Status == EnrollmentStatus.Cancelled));
        Assert.AreEqual(BattleStatus.Finished, tournament.Rounds[0].Battles[0].Status);
        Assert.AreEqual(BattleStatus.Cancelled, tournament.Rounds[0].Battles[1].Status);
    }

    private static (Tournament Tournament, IReadOnlyList<Enrollment> Enrollments) CreateSuspendedTournament()
    {
        var (tournament, enrollments) = CreateInProgressTournament();
        Assert.IsFalse(tournament.Suspend(ValidSuspensionReason).HasErrors);
        return (tournament, enrollments);
    }

    [TestMethod]
    public void Should_RejectRoundGenerationAndKeepRounds_When_TournamentIsSuspended()
    {
        var (tournament, enrollments) = CreateSuspendedTournament();
        foreach(var battle in tournament.Rounds.SelectMany(round => round.Battles))
        {
            SetBattleStatus(battle, BattleStatus.Finished);
        }

        var (round, notification) = tournament.GenerateRound(enrollments.Take(2).Select(e => e.Player).ToList(),
            new EloDescendingPairing(), new Mock<IRandomPlayerSelector>().Object);

        Assert.IsNull(round);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.HasCount(1, tournament.Rounds);
        Assert.AreEqual(TournamentStatus.Suspended, tournament.Status);
    }

    [TestMethod]
    public void Should_RejectFinishAndKeepSuspended_When_TournamentIsSuspended()
    {
        var (tournament, enrollments) = CreateSuspendedTournament();
        foreach(var battle in tournament.Rounds.SelectMany(round => round.Battles))
        {
            SetBattleStatus(battle, BattleStatus.Finished);
        }

        var notification = tournament.Finish([enrollments[0]]);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(TournamentStatus.Suspended, tournament.Status);
        Assert.IsNull(tournament.Champion);
    }

    [TestMethod]
    public void Should_RejectUpdateAndKeepData_When_TournamentIsSuspended()
    {
        var (tournament, _) = CreateSuspendedTournament();
        var originalName = tournament.Name;

        var notification = UpdateWith(tournament);

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(originalName, tournament.Name);
    }

    [TestMethod]
    public void Should_RejectRequiredSkillAndEnrollmentChanges_When_TournamentIsSuspended()
    {
        var (tournament, _) = CreateSuspendedTournament();
        var (player, _) = User.Create("Luis", "Perez", "nuevo@mail.com", "nuevop",
            "hashedPassword", new DateOnly(2000, 1, 1), Role.Player);
        Assert.IsNotNull(player);

        var requiredNotification = tournament.AddRequiredSkill(CreateRequiredCandidate(), []);
        var (enrollment, enrollmentNotification) = Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []);

        Assert.AreEqual(NotificationErrorKind.Conflict, requiredNotification.Errors.Single().Kind);
        Assert.IsEmpty(tournament.RequiredSkills);
        Assert.IsNull(enrollment);
        Assert.AreEqual(NotificationErrorKind.Conflict, enrollmentNotification.Errors.Single().Kind);
    }

    [TestMethod]
    public void Should_ReportActiveOrganizerCommitment_When_TournamentIsSuspended()
    {
        var (tournament, _) = CreateSuspendedTournament();

        var notification = tournament.ValidateActiveOrganizerCommitment();

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
    }
}
