using DataAccess;
using DataAccess.Repositories;
using Domain.Entities;
using Domain.Enums;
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
            organizer);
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
        var inRange = CreateTournament(organizer, "TORNEO1", startDate: new DateTime(2026, 10, 10));
        var outOfRange = CreateTournament(organizer, "TORNEO2", startDate: new DateTime(2026, 11, 10));
        _repository.Add(inRange);
        _repository.Add(outOfRange);
        var allStatuses = new[] { TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Finished, TournamentStatus.Cancelled };

        var tournaments = _repository.GetAll(new TournamentFilter(allStatuses,
            dateFrom: new DateTime(2026, 10, 1), dateTo: new DateTime(2026, 10, 31)));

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
}
