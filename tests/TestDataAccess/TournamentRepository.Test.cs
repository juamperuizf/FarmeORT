using DataAccess;
using DataAccess.Randomization;
using DataAccess.Repositories;
using Domain.Entities;
using Domain.Enums;
using Domain.Matchmaking;
using IDataAccess;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace TestDataAccess;

[TestClass]
public class TournamentRepositoryTests
{
    private SqliteConnection _connection = null!;
    private FarmeOrtDbContext _context = null!;
    private TournamentRepository _repository = null!;

    [TestInitialize]
    public void SetUp()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(_connection).Options;
        _context = new FarmeOrtDbContext(options);
        _context.Database.EnsureCreated();
        _repository = new TournamentRepository(_context);
    }

    [TestCleanup]
    public void TearDown()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private User AddOrganizer()
    {
        var (organizer, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag", "hashed-value",
            new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(organizer);
        _context.Users.Add(organizer);
        _context.SaveChanges();
        return organizer;
    }

    private static Tournament CreateTournament(User organizer, string code = "TORNEO1", string name = "Copa FarmeORT",
        DateTime? startDate = null)
    {
        var effectiveStartDate = startDate ?? DateTime.Now.AddDays(7);
        var (tournament, _) = Tournament.Create(code, name,
            "Torneo de prueba con descripcion valida", effectiveStartDate, effectiveStartDate.AddDays(14), 16,
            organizer, EloRule.StandardId);
        Assert.IsNotNull(tournament);
        return tournament;
    }

    private static void SetStatus(Tournament tournament, TournamentStatus status)
    {
        // Las transiciones de estado (Cancel/Finish/generar ronda) llegan en PRs futuros (#13/#16/#20);
        // se fuerza el estado por reflection solo para poder testear la visibilidad de la consulta.
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);
    }

    [TestMethod]
    public void Should_PersistTournament_When_TournamentIsAdded()
    {
        var organizer = AddOrganizer();
        var tournament = CreateTournament(organizer);

        _repository.Add(tournament);

        _context.ChangeTracker.Clear();
        var stored = _context.Tournaments.Single();
        Assert.AreEqual(tournament.Id, stored.Id);
        Assert.AreEqual("TORNEO1", stored.Code);
        Assert.AreEqual(TournamentStatus.Open, stored.Status);
    }

    [TestMethod]
    public void Should_ReturnTrue_When_CodeIsAlreadyRegistered()
    {
        var organizer = AddOrganizer();
        _repository.Add(CreateTournament(organizer));

        var exists = _repository.ExistsByCode("TORNEO1");

        Assert.IsTrue(exists);
    }

    [TestMethod]
    public void Should_ReturnFalse_When_CodeIsNotRegistered()
    {
        var exists = _repository.ExistsByCode("TORNEO1");

        Assert.IsFalse(exists);
    }

    [TestMethod]
    public void Should_ReturnOnlyTournamentsInVisibleStatuses_When_NoOtherFiltersAreGiven()
    {
        var organizer = AddOrganizer();
        var open = CreateTournament(organizer, "TORNEO1");
        var cancelled = CreateTournament(organizer, "TORNEO2");
        SetStatus(cancelled, TournamentStatus.Cancelled);
        _repository.Add(open);
        _repository.Add(cancelled);

        var visibleOnly = new TournamentFilter([TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Finished]);
        var tournaments = _repository.GetAll(visibleOnly);

        CollectionAssert.AreEqual(new[] { "TORNEO1" }, tournaments.Select(t => t.Code).ToArray());
    }

    [TestMethod]
    public void Should_ReturnOnlyTournamentsOfStatus_When_StatusFilterIsGiven()
    {
        var organizer = AddOrganizer();
        var open = CreateTournament(organizer, "TORNEO1");
        var inProgress = CreateTournament(organizer, "TORNEO2");
        SetStatus(inProgress, TournamentStatus.InProgress);
        _repository.Add(open);
        _repository.Add(inProgress);
        var allStatuses = new[] { TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Finished, TournamentStatus.Cancelled };

        var tournaments = _repository.GetAll(new TournamentFilter(allStatuses, TournamentStatus.InProgress));

        CollectionAssert.AreEqual(new[] { "TORNEO2" }, tournaments.Select(t => t.Code).ToArray());
    }

    [TestMethod]
    public void Should_ReturnOnlyTournamentsStartingWithinRange_When_DateFiltersAreGiven()
    {
        var organizer = AddOrganizer();
        var referenceDate = DateTime.Today.AddDays(7);
        var inRange = CreateTournament(organizer, "TORNEO1", startDate: referenceDate.AddDays(10));
        var outOfRange = CreateTournament(organizer, "TORNEO2", startDate: referenceDate.AddDays(40));
        _repository.Add(inRange);
        _repository.Add(outOfRange);
        var allStatuses = new[] { TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Finished, TournamentStatus.Cancelled };

        var tournaments = _repository.GetAll(new TournamentFilter(allStatuses,
            dateFrom: referenceDate, dateTo: referenceDate.AddDays(30)));

        CollectionAssert.AreEqual(new[] { "TORNEO1" }, tournaments.Select(t => t.Code).ToArray());
    }

    [TestMethod]
    public void Should_ReturnTournamentsWhoseNameContainsText_When_NameFilterIsGiven()
    {
        var organizer = AddOrganizer();
        var matching = CreateTournament(organizer, "TORNEO1", "Copa FarmeORT");
        var other = CreateTournament(organizer, "TORNEO2", "Liga de Verano");
        _repository.Add(matching);
        _repository.Add(other);
        var allStatuses = new[] { TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Finished, TournamentStatus.Cancelled };

        var tournaments = _repository.GetAll(new TournamentFilter(allStatuses, name: "farme"));

        CollectionAssert.AreEqual(new[] { "TORNEO1" }, tournaments.Select(t => t.Code).ToArray());
    }

    [TestMethod]
    public void Should_ReturnTournament_When_IdExists()
    {
        var organizer = AddOrganizer();
        var tournament = CreateTournament(organizer, "TORNEO1");
        _repository.Add(tournament);
        _context.ChangeTracker.Clear();

        var found = _repository.GetById(tournament.Id);

        Assert.IsNotNull(found);
        Assert.AreEqual("TORNEO1", found.Code);
    }

    [TestMethod]
    public void Should_ReturnNull_When_IdDoesNotExist()
    {
        var organizer = AddOrganizer();
        _repository.Add(CreateTournament(organizer, "TORNEO1"));

        var found = _repository.GetById(Guid.NewGuid());

        Assert.IsNull(found);
    }

    [TestMethod]
    public void Should_PersistChanges_When_TournamentIsUpdated()
    {
        var organizer = AddOrganizer();
        _repository.Add(CreateTournament(organizer));
        _context.ChangeTracker.Clear();
        var tournament = _repository.GetById(_context.Tournaments.Single().Id);
        Assert.IsNotNull(tournament);
        var start = DateTime.Now.AddDays(10);
        var end = DateTime.Now.AddDays(30);
        tournament.Update("Copa FarmeORT 2", "Descripcion actualizada del torneo valida", start, end, 32,
            tournament.Organizer, acceptedCount: 0);

        _repository.Update(tournament);

        _context.ChangeTracker.Clear();
        var stored = _context.Tournaments.Include(t => t.Organizer).Single();
        Assert.AreEqual("TORNEO1", stored.Code);
        Assert.AreEqual("Copa FarmeORT 2", stored.Name);
        Assert.AreEqual("Descripcion actualizada del torneo valida", stored.Description);
        Assert.AreEqual(start, stored.StartDate);
        Assert.AreEqual(end, stored.EndDate);
        Assert.AreEqual(32, stored.Capacity);
        Assert.AreEqual(organizer.Id, stored.Organizer.Id);
        Assert.AreEqual(TournamentStatus.Open, stored.Status);
    }

    [TestMethod]
    public void Should_LoadOrganizer_When_TournamentIsReadById()
    {
        var organizer = AddOrganizer();
        var tournament = CreateTournament(organizer, "TORNEO1");
        _repository.Add(tournament);
        _context.ChangeTracker.Clear();

        var found = _repository.GetById(tournament.Id);

        Assert.IsNotNull(found);
        Assert.IsNotNull(found.Organizer);
        Assert.AreEqual(organizer.Id, found.Organizer.Id);
    }

    [TestMethod]
    public void Should_LoadOrganizer_When_TournamentsAreListed()
    {
        var organizer = AddOrganizer();
        _repository.Add(CreateTournament(organizer, "TORNEO1"));
        _context.ChangeTracker.Clear();
        var allStatuses = new[] { TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Finished, TournamentStatus.Cancelled };

        var tournaments = _repository.GetAll(new TournamentFilter(allStatuses));

        Assert.AreEqual(organizer.Id, tournaments.Single().Organizer.Id);
    }

    [TestMethod]
    public void Should_LoadEnrollments_When_TournamentsAreListed()
    {
        var organizer = AddOrganizer();
        var tournament = CreateTournament(organizer, "TORNEO1");
        var accepted = Enrollment.Create(AddPlayer("luisp"), tournament, DateTime.UtcNow, false, 0, []).Enrollment!;
        var cancelled = Enrollment.Create(AddPlayer("anap"), tournament, DateTime.UtcNow, false, 1, []).Enrollment!;
        Assert.IsFalse(cancelled.Cancel().HasErrors);
        _repository.Add(tournament);
        _context.ChangeTracker.Clear();
        var allStatuses = new[] { TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Finished, TournamentStatus.Cancelled };

        var tournaments = _repository.GetAll(new TournamentFilter(allStatuses));

        var listed = tournaments.Single();
        Assert.HasCount(2, listed.Enrollments);
        Assert.AreEqual(1, listed.AcceptedEnrollmentsCount);
        Assert.AreEqual(accepted.Id, listed.Enrollments.Single(enrollment =>
            enrollment.Status == EnrollmentStatus.Accepted).Id);
    }

    [TestMethod]
    public void Should_PersistRequiredSkills_When_TournamentIsUpdatedWithRequiredSkill()
    {
        var organizer = AddOrganizer();
        var tournament = CreateTournament(organizer, "TORNEO1");
        _repository.Add(tournament);
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        _context.Skills.Add(skill);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
        var loaded = _repository.GetById(tournament.Id);
        Assert.IsNotNull(loaded);
        var loadedSkill = _context.Skills.Single();
        loaded.AddRequiredSkill(loadedSkill, []);

        _repository.Update(loaded);

        _context.ChangeTracker.Clear();
        var stored = _repository.GetById(tournament.Id);
        Assert.IsNotNull(stored);
        Assert.AreEqual(skill.Id, stored.RequiredSkills.Single().Id);
    }

    [TestMethod]
    public void Should_RemoveRequiredSkillLink_When_TournamentIsUpdatedAfterRemoval()
    {
        var organizer = AddOrganizer();
        var tournament = CreateTournament(organizer, "TORNEO1");
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        tournament.AddRequiredSkill(skill, []);
        _repository.Add(tournament);
        _context.ChangeTracker.Clear();
        var loaded = _repository.GetById(tournament.Id);
        Assert.IsNotNull(loaded);
        loaded.RemoveRequiredSkill(skill.Id);

        _repository.Update(loaded);

        _context.ChangeTracker.Clear();
        var stored = _repository.GetById(tournament.Id);
        Assert.IsNotNull(stored);
        Assert.IsEmpty(stored.RequiredSkills);
        Assert.AreEqual(1, _context.Skills.Count());
    }

    [TestMethod]
    public void Should_ReturnOnlyTournamentsRequiringSkill_When_RequiredSkillFilterIsGiven()
    {
        var organizer = AddOrganizer();
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        var requiring = CreateTournament(organizer, "TORNEO1");
        requiring.AddRequiredSkill(skill, []);
        _repository.Add(requiring);
        _repository.Add(CreateTournament(organizer, "TORNEO2"));
        _context.ChangeTracker.Clear();
        var allStatuses = new[] { TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Finished, TournamentStatus.Cancelled };

        var tournaments = _repository.GetAll(new TournamentFilter(allStatuses, requiredSkillId: skill.Id));

        CollectionAssert.AreEqual(new[] { "TORNEO1" }, tournaments.Select(t => t.Code).ToArray());
    }

    [TestMethod]
    public void Should_ReturnOnlyTournamentsOrganizedByUser_When_OrganizerIdIsGiven()
    {
        var organizer = AddOrganizer();
        var (other, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop", "hashed-value",
            new DateOnly(1990, 1, 1), Role.Organizer);
        _context.Users.Add(other!);
        _context.SaveChanges();
        var cancelled = CreateTournament(organizer, "TORNEO2");
        SetStatus(cancelled, TournamentStatus.Cancelled);
        _repository.Add(CreateTournament(organizer, "TORNEO1"));
        _repository.Add(cancelled);
        _repository.Add(CreateTournament(other!, "TORNEO3"));
        _context.ChangeTracker.Clear();

        var tournaments = _repository.GetByOrganizerId(organizer.Id);

        CollectionAssert.AreEquivalent(new[] { "TORNEO1", "TORNEO2" }, tournaments.Select(t => t.Code).ToArray());
        Assert.IsTrue(tournaments.Any(t => t.Status == TournamentStatus.Cancelled));
    }

    private User AddPlayer(string nickname)
    {
        var (player, _) = User.Create("Luis", "Perez", $"{nickname}@mail.com", nickname, "hashed-value",
            new DateOnly(2000, 1, 1), Role.Player);
        Assert.IsNotNull(player);
        _context.Users.Add(player);
        _context.SaveChanges();
        return player;
    }

    [TestMethod]
    public void Should_PersistChampionAndFinishedStatus_When_TournamentIsFinished()
    {
        var organizer = AddOrganizer();
        var player = AddPlayer("luisp");
        var tournament = CreateTournament(organizer);
        Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []);
        SetStatus(tournament, TournamentStatus.InProgress);
        _repository.Add(tournament);
        _context.ChangeTracker.Clear();
        var stored = _repository.GetById(tournament.Id);
        Assert.IsNotNull(stored);
        var notification = stored.Finish(stored.Enrollments.Where(e => e.Status == EnrollmentStatus.Accepted).ToList());
        Assert.IsFalse(notification.HasErrors);

        _repository.Update(stored);

        _context.ChangeTracker.Clear();
        var reloaded = _context.Tournaments.Include(t => t.Champion).Single();
        Assert.AreEqual(TournamentStatus.Finished, reloaded.Status);
        Assert.IsNotNull(reloaded.Champion);
        Assert.AreEqual(player.Id, reloaded.Champion.Id);
    }

    [TestMethod]
    public void Should_LoadChampion_When_FinishedTournamentIsReadById()
    {
        var organizer = AddOrganizer();
        var player = AddPlayer("luisp");
        var tournament = CreateTournament(organizer);
        SetStatus(tournament, TournamentStatus.Finished);
        typeof(Tournament).GetProperty(nameof(Tournament.Champion))!.SetValue(tournament, player);
        _repository.Add(tournament);
        _context.ChangeTracker.Clear();

        var found = _repository.GetById(tournament.Id);

        Assert.IsNotNull(found);
        Assert.IsNotNull(found.Champion);
        Assert.AreEqual(player.Id, found.Champion.Id);
    }

    [TestMethod]
    public void Should_RejectTournament_When_EloRuleDoesNotExist()
    {
        var organizer = AddOrganizer();
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer, Guid.NewGuid());
        Assert.IsNotNull(tournament);

        Assert.ThrowsExactly<DbUpdateException>(() => _repository.Add(tournament));
    }

    [TestMethod]
    public void Should_PersistEloRuleId_When_TournamentIsAddedWithRule()
    {
        var organizer = AddOrganizer();
        var (rule, _) = EloRule.Create("Intensiva", 48);
        Assert.IsNotNull(rule);
        _context.EloRules.Add(rule);
        _context.SaveChanges();
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer, rule.Id);
        Assert.IsNotNull(tournament);

        _repository.Add(tournament);

        _context.ChangeTracker.Clear();
        Assert.AreEqual(rule.Id, _repository.GetById(tournament.Id)!.EloRuleId);
    }

    [TestMethod]
    public void Should_PersistStandardRule_When_TournamentIsAddedWithoutRule()
    {
        var tournament = CreateTournament(AddOrganizer());

        _repository.Add(tournament);

        _context.ChangeTracker.Clear();
        Assert.AreEqual(EloRule.StandardId, _repository.GetById(tournament.Id)!.EloRuleId);
    }

    [TestMethod]
    public void Should_PersistSuspendedStatusAndReason_When_SuspendedTournamentIsUpdated()
    {
        var tournament = CreateTournament(AddOrganizer());
        SetStatus(tournament, TournamentStatus.InProgress);
        _repository.Add(tournament);
        _context.ChangeTracker.Clear();
        var stored = _repository.GetById(tournament.Id)!;
        Assert.IsFalse(stored.Suspend("Corte de luz en el estadio").HasErrors);

        _repository.Update(stored);

        _context.ChangeTracker.Clear();
        var reloaded = _context.Tournaments.Single();
        Assert.AreEqual(TournamentStatus.Suspended, reloaded.Status);
        Assert.AreEqual("Corte de luz en el estadio", reloaded.SuspensionReason);
    }

    [TestMethod]
    public void Should_LimitSuspensionReasonColumnTo200Characters_When_ModelIsBuilt()
    {
        var property = _context.Model.FindEntityType(typeof(Tournament))!
            .FindProperty(nameof(Tournament.SuspensionReason))!;

        Assert.AreEqual(200, property.GetMaxLength());
        Assert.IsTrue(property.IsNullable);
    }
}

[TestClass]
public class TournamentCancellationTests
{
    private SqliteConnection _connection = null!;
    private FarmeOrtDbContext _context = null!;
    private TournamentRepository _tournamentRepository = null!;
    private EnrollmentRepository _enrollmentRepository = null!;
    private Tournament _tournament = null!;

    [TestInitialize]
    public void SetUp()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(_connection).Options;
        _context = new FarmeOrtDbContext(options);
        _context.Database.EnsureCreated();
        _tournamentRepository = new TournamentRepository(_context);
        _enrollmentRepository = new EnrollmentRepository(_context);
        _tournament = SeedTournamentWithTwoAcceptedEnrollments();
    }

    [TestCleanup]
    public void TearDown()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [TestMethod]
    public void Should_PersistTournamentAndEnrollmentsTogether_When_CancellationIsSaved()
    {
        var tournament = _tournamentRepository.GetById(_tournament.Id)!;
        var accepted = _enrollmentRepository.GetAcceptedByTournamentId(_tournament.Id);

        var notification = tournament.Cancel(accepted);
        _tournamentRepository.Update(tournament);
        _context.ChangeTracker.Clear();

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(TournamentStatus.Cancelled, _context.Tournaments.Single().Status);
        Assert.IsTrue(_context.Enrollments.All(enrollment => enrollment.Status == EnrollmentStatus.Cancelled));
        Assert.AreEqual(2, _context.Enrollments.Count());
    }

    [TestMethod]
    public void Should_NotPersistAnyChange_When_SaveChangesFailsDuringCancellation()
    {
        var tournament = _tournamentRepository.GetById(_tournament.Id)!;
        var accepted = _enrollmentRepository.GetAcceptedByTournamentId(_tournament.Id);
        tournament.Cancel(accepted);
        _context.Users.Add(DuplicateOfAnExistingUser());

        Assert.Throws<DbUpdateException>(() => _tournamentRepository.Update(tournament));
        _context.ChangeTracker.Clear();

        Assert.AreEqual(TournamentStatus.Open, _context.Tournaments.Single().Status);
        Assert.IsTrue(_context.Enrollments.All(enrollment => enrollment.Status == EnrollmentStatus.Accepted));
    }

    private static User CreateUser(string email, string nickname, Role role)
    {
        var (user, _) = User.Create("Ana", "Gomez", email, nickname, "hashed-value", new DateOnly(1990, 1, 1), role);
        Assert.IsNotNull(user);
        return user;
    }

    private static User DuplicateOfAnExistingUser()
    {
        return CreateUser("bruno@mail.com", "duplicatep", Role.Player);
    }

    private Tournament SeedTournamentWithTwoAcceptedEnrollments()
    {
        var organizer = CreateUser("org@mail.com", "orgg", Role.Organizer);
        var first = CreateUser("bruno@mail.com", "brunop", Role.Player);
        var second = CreateUser("luis@mail.com", "luisp", Role.Player);
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer, EloRule.StandardId);
        Assert.IsNotNull(tournament);
        _context.Tournaments.Add(tournament);
        _context.Enrollments.Add(Enrollment.Create(first, tournament, DateTime.UtcNow, false, 0, []).Enrollment!);
        _context.Enrollments.Add(Enrollment.Create(second, tournament, DateTime.UtcNow, false, 1, []).Enrollment!);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
        return tournament;
    }
}

[TestClass]
public class RoundPersistenceTests
{
    private SqliteConnection _connection = null!;
    private FarmeOrtDbContext _context = null!;
    private TournamentRepository _tournamentRepository = null!;
    private EnrollmentRepository _enrollmentRepository = null!;
    private Tournament _tournament = null!;

    [TestInitialize]
    public void SetUp()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(_connection).Options;
        _context = new FarmeOrtDbContext(options);
        _context.Database.EnsureCreated();
        _tournamentRepository = new TournamentRepository(_context);
        _enrollmentRepository = new EnrollmentRepository(_context);
        _tournament = SeedTournament();
    }

    [TestCleanup]
    public void TearDown()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [TestMethod]
    public void Should_PersistRoundAndBattlesTogether_When_FirstRoundIsSaved()
    {
        var tournament = _tournamentRepository.GetById(_tournament.Id)!;
        var players = _context.Users.Where(user => user.Role == Role.Player).ToList();
        var (round, notification) = tournament.GenerateRound(players, new EloDescendingPairing(),
            new RandomPlayerSelector(Random.Shared));
        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(round);
        var startingPlayers = round.Battles.ToDictionary(battle => battle.Id, battle => battle.StartingPlayer.Id);

        _tournamentRepository.AddRound(round);
        _context.ChangeTracker.Clear();

        Assert.AreEqual(TournamentStatus.InProgress, _context.Tournaments.Single().Status);
        var stored = _context.Rounds.Include(saved => saved.Battles).ThenInclude(battle => battle.StartingPlayer)
            .Include(saved => saved.Battles).ThenInclude(battle => battle.CurrentPlayer).Single();
        Assert.AreEqual(round.Id, stored.Id);
        Assert.AreEqual(1, stored.Number);
        Assert.HasCount(2, stored.Battles);
        Assert.IsTrue(stored.Battles.All(battle => battle.Status == BattleStatus.Pending));
        foreach(var battle in stored.Battles)
        {
            Assert.AreEqual(startingPlayers[battle.Id], battle.StartingPlayer.Id);
            Assert.AreEqual(battle.StartingPlayer.Id, battle.CurrentPlayer!.Id);
        }

        Assert.AreEqual(5, _context.Users.Count());
        Assert.AreEqual(1, _context.Tournaments.Count());
    }

    private Tournament SeedTournament()
    {
        var organizer = CreateUser("organizer", Role.Organizer);
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, organizer, EloRule.StandardId);
        Assert.IsNotNull(tournament);
        _context.Tournaments.Add(tournament);
        for(var index = 0; index < 4; index++)
        {
            var player = CreateUser($"player{index}", Role.Player);
            var enrollment = Enrollment.Create(player, tournament, DateTime.UtcNow, false, index, []).Enrollment!;
            _context.Enrollments.Add(enrollment);
        }

        _context.SaveChanges();
        _context.ChangeTracker.Clear();
        return tournament;
    }

    [TestMethod]
    public void Should_LoadAcceptedPlayers_When_RoundParticipantsAreQueried()
    {
        var accepted = _enrollmentRepository.GetAcceptedByTournamentId(_tournament.Id);

        Assert.HasCount(4, accepted);
        Assert.IsTrue(accepted.All(enrollment => enrollment.Status == EnrollmentStatus.Accepted));
        Assert.IsTrue(accepted.All(enrollment => enrollment.Player is not null));
        CollectionAssert.AreEquivalent(new[] { "player0", "player1", "player2", "player3" },
            accepted.Select(enrollment => enrollment.Player.Nickname).ToArray());
        Assert.IsTrue(accepted.All(enrollment => _context.Entry(enrollment).State == EntityState.Unchanged));
    }

    [TestMethod]
    public void Should_LoadTournamentBracket_When_TournamentIsReadAgain()
    {
        var tournament = _tournamentRepository.GetById(_tournament.Id)!;
        var players = _enrollmentRepository.GetAcceptedByTournamentId(tournament.Id).Select(enrollment => enrollment.Player).ToList();
        var round = tournament.GenerateRound(players, new EloDescendingPairing(), new RandomPlayerSelector(Random.Shared)).Round!;
        typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(round.Battles[0], BattleStatus.Finished);
        typeof(Battle).GetProperty(nameof(Battle.Winner))!.SetValue(round.Battles[0], round.Battles[0].PlayerA);
        _tournamentRepository.AddRound(round);
        _context.ChangeTracker.Clear();

        var stored = _tournamentRepository.GetById(tournament.Id);

        Assert.IsNotNull(stored);
        Assert.HasCount(4, stored.Enrollments);
        Assert.IsTrue(stored.Enrollments.All(enrollment => enrollment.Player is not null));
        Assert.HasCount(1, stored.Rounds);
        Assert.AreEqual(round.Id, stored.Rounds[0].Id);
        Assert.HasCount(2, stored.Rounds[0].Battles);
        foreach(var battle in round.Battles)
        {
            var loaded = stored.Rounds[0].Battles.Single(item => item.Id == battle.Id);
            Assert.AreEqual(battle.PlayerA.Id, loaded.PlayerA.Id);
            Assert.AreEqual(battle.PlayerB.Id, loaded.PlayerB.Id);
            Assert.AreEqual(battle.StartingPlayer.Id, loaded.StartingPlayer.Id);
            Assert.AreEqual(battle.CurrentPlayer!.Id, loaded.CurrentPlayer!.Id);
            Assert.AreEqual(battle.Winner?.Id, loaded.Winner?.Id);
        }
    }

    [TestMethod]
    public void Should_NotPersistPartialRound_When_SaveFails()
    {
        var tournament = _tournamentRepository.GetById(_tournament.Id)!;
        var players = _enrollmentRepository.GetAcceptedByTournamentId(tournament.Id).Select(enrollment => enrollment.Player).ToList();
        var round = tournament.GenerateRound(players, new EloDescendingPairing(), new RandomPlayerSelector(Random.Shared)).Round!;
        _context.Users.Add(CreateUser("player0", Role.Player));

        Assert.Throws<DbUpdateException>(() => _tournamentRepository.AddRound(round));
        _context.ChangeTracker.Clear();

        Assert.AreEqual(TournamentStatus.Open, _context.Tournaments.Single().Status);
        Assert.AreEqual(0, _context.Rounds.Count());
        Assert.AreEqual(0, _context.Battles.Count());
        Assert.AreEqual(5, _context.Users.Count());
    }

    [TestMethod]
    public void Should_PersistBattleCancellation_When_TournamentCancellationIsSaved()
    {
        var tournament = _tournamentRepository.GetById(_tournament.Id)!;
        var players = _enrollmentRepository.GetAcceptedByTournamentId(tournament.Id).Select(enrollment => enrollment.Player).ToList();
        var round = tournament.GenerateRound(players, new EloDescendingPairing(), new RandomPlayerSelector(Random.Shared)).Round!;
        typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(round.Battles[0], BattleStatus.Finished);
        _tournamentRepository.AddRound(round);
        _context.ChangeTracker.Clear();
        var loaded = _tournamentRepository.GetById(tournament.Id)!;

        var notification = loaded.Cancel(_enrollmentRepository.GetAcceptedByTournamentId(tournament.Id));
        _tournamentRepository.Update(loaded);
        _context.ChangeTracker.Clear();

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(TournamentStatus.Cancelled, _context.Tournaments.Single().Status);
        var storedBattles = _context.Battles.ToList();
        Assert.AreEqual(BattleStatus.Finished, storedBattles.Single(battle => battle.Id == round.Battles[0].Id).Status);
        Assert.AreEqual(BattleStatus.Cancelled, storedBattles.Single(battle => battle.Id == round.Battles[1].Id).Status);
        Assert.IsTrue(_context.Enrollments.All(enrollment => enrollment.Status == EnrollmentStatus.Cancelled));
    }

    [TestMethod]
    public void Should_RejectDuplicateRoundNumber_When_RoundIsSaved()
    {
        var tournament = _tournamentRepository.GetById(_tournament.Id)!;
        var players = _enrollmentRepository.GetAcceptedByTournamentId(tournament.Id).Select(enrollment => enrollment.Player).ToList();
        var first = tournament.GenerateRound(players, new EloDescendingPairing(), new RandomPlayerSelector(Random.Shared)).Round!;
        foreach(var battle in first.Battles)
        {
            typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, BattleStatus.Finished);
        }

        _tournamentRepository.AddRound(first);
        var duplicate = tournament.GenerateRound(players.Take(2).ToList(), new EloDescendingPairing(),
            new RandomPlayerSelector(Random.Shared)).Round!;
        typeof(Round).GetProperty(nameof(Round.Number))!.SetValue(duplicate, first.Number);

        Assert.Throws<DbUpdateException>(() => _tournamentRepository.AddRound(duplicate));
        _context.ChangeTracker.Clear();

        Assert.AreEqual(1, _context.Rounds.Count());
        Assert.AreEqual(2, _context.Battles.Count());
    }

    [TestMethod]
    public void Should_RejectNextRound_When_PersistedBattlesRemainUnresolved()
    {
        var tournament = _tournamentRepository.GetById(_tournament.Id)!;
        var players = _enrollmentRepository.GetAcceptedByTournamentId(tournament.Id).Select(enrollment => enrollment.Player).ToList();
        var first = tournament.GenerateRound(players, new EloDescendingPairing(), new RandomPlayerSelector(Random.Shared)).Round!;
        _tournamentRepository.AddRound(first);
        _context.ChangeTracker.Clear();
        var loaded = _tournamentRepository.GetById(tournament.Id)!;

        var (round, notification) = loaded.GenerateRound(players, new EloDescendingPairing(), new RandomPlayerSelector(Random.Shared));

        Assert.IsNull(round);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(1, _context.Rounds.Count());
        Assert.AreEqual(2, _context.Battles.Count());
    }

    private static User CreateUser(string nickname, Role role)
    {
        var (user, _) = User.Create("Ana", "Gomez", $"{nickname}@mail.com", nickname,
            "hashed-value", new DateOnly(1990, 1, 1), role);
        Assert.IsNotNull(user);
        return user;
    }
}
