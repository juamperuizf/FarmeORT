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

    private async Task<User> AddOrganizerAsync()
    {
        var (organizer, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag", "hashed-value",
            new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(organizer);
        _context.Users.Add(organizer);
        await _context.SaveChangesAsync();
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
    public async Task Should_PersistTournament_When_TournamentIsAdded()
    {
        var organizer = await AddOrganizerAsync();
        var tournament = CreateTournament(organizer);

        await _repository.AddAsync(tournament);

        _context.ChangeTracker.Clear();
        var stored = await _context.Tournaments.SingleAsync();
        Assert.AreEqual(tournament.Id, stored.Id);
        Assert.AreEqual("TORNEO1", stored.Code);
        Assert.AreEqual(TournamentStatus.Open, stored.Status);
    }

    [TestMethod]
    public async Task Should_ReturnTrue_When_CodeIsAlreadyRegistered()
    {
        var organizer = await AddOrganizerAsync();
        await _repository.AddAsync(CreateTournament(organizer));

        var exists = await _repository.ExistsByCodeAsync("TORNEO1");

        Assert.IsTrue(exists);
    }

    [TestMethod]
    public async Task Should_ReturnFalse_When_CodeIsNotRegistered()
    {
        var exists = await _repository.ExistsByCodeAsync("TORNEO1");

        Assert.IsFalse(exists);
    }

    [TestMethod]
    public async Task Should_ReturnOnlyTournamentsInVisibleStatuses_When_NoOtherFiltersAreGiven()
    {
        var organizer = await AddOrganizerAsync();
        var open = CreateTournament(organizer, "TORNEO1");
        var cancelled = CreateTournament(organizer, "TORNEO2");
        SetStatus(cancelled, TournamentStatus.Cancelled);
        await _repository.AddAsync(open);
        await _repository.AddAsync(cancelled);

        var visibleOnly = new TournamentFilter([TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Finished]);
        var tournaments = await _repository.GetAllAsync(visibleOnly);

        CollectionAssert.AreEqual(new[] { "TORNEO1" }, tournaments.Select(t => t.Code).ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnOnlyTournamentsOfStatus_When_StatusFilterIsGiven()
    {
        var organizer = await AddOrganizerAsync();
        var open = CreateTournament(organizer, "TORNEO1");
        var inProgress = CreateTournament(organizer, "TORNEO2");
        SetStatus(inProgress, TournamentStatus.InProgress);
        await _repository.AddAsync(open);
        await _repository.AddAsync(inProgress);
        var allStatuses = new[] { TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Finished, TournamentStatus.Cancelled };

        var tournaments = await _repository.GetAllAsync(new TournamentFilter(allStatuses, TournamentStatus.InProgress));

        CollectionAssert.AreEqual(new[] { "TORNEO2" }, tournaments.Select(t => t.Code).ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnOnlyTournamentsStartingWithinRange_When_DateFiltersAreGiven()
    {
        var organizer = await AddOrganizerAsync();
        var inRange = CreateTournament(organizer, "TORNEO1", startDate: new DateTime(2026, 10, 10));
        var outOfRange = CreateTournament(organizer, "TORNEO2", startDate: new DateTime(2026, 11, 10));
        await _repository.AddAsync(inRange);
        await _repository.AddAsync(outOfRange);
        var allStatuses = new[] { TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Finished, TournamentStatus.Cancelled };

        var tournaments = await _repository.GetAllAsync(new TournamentFilter(allStatuses,
            dateFrom: new DateTime(2026, 10, 1), dateTo: new DateTime(2026, 10, 31)));

        CollectionAssert.AreEqual(new[] { "TORNEO1" }, tournaments.Select(t => t.Code).ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnTournamentsWhoseNameContainsText_When_NameFilterIsGiven()
    {
        var organizer = await AddOrganizerAsync();
        var matching = CreateTournament(organizer, "TORNEO1", "Copa FarmeORT");
        var other = CreateTournament(organizer, "TORNEO2", "Liga de Verano");
        await _repository.AddAsync(matching);
        await _repository.AddAsync(other);
        var allStatuses = new[] { TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Finished, TournamentStatus.Cancelled };

        var tournaments = await _repository.GetAllAsync(new TournamentFilter(allStatuses, name: "farme"));

        CollectionAssert.AreEqual(new[] { "TORNEO1" }, tournaments.Select(t => t.Code).ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnTournament_When_IdExists()
    {
        var organizer = await AddOrganizerAsync();
        var tournament = CreateTournament(organizer, "TORNEO1");
        await _repository.AddAsync(tournament);
        _context.ChangeTracker.Clear();

        var found = await _repository.GetByIdAsync(tournament.Id);

        Assert.IsNotNull(found);
        Assert.AreEqual("TORNEO1", found.Code);
    }

    [TestMethod]
    public async Task Should_ReturnNull_When_IdDoesNotExist()
    {
        var organizer = await AddOrganizerAsync();
        await _repository.AddAsync(CreateTournament(organizer, "TORNEO1"));

        var found = await _repository.GetByIdAsync(Guid.NewGuid());

        Assert.IsNull(found);
    }

    [TestMethod]
    public async Task Should_PersistChanges_When_TournamentIsUpdated()
    {
        var organizer = await AddOrganizerAsync();
        await _repository.AddAsync(CreateTournament(organizer));
        _context.ChangeTracker.Clear();
        var tournament = await _repository.GetByIdAsync(_context.Tournaments.Single().Id);
        Assert.IsNotNull(tournament);
        var start = DateTime.Now.AddDays(10);
        var end = DateTime.Now.AddDays(30);
        tournament.Update("Copa FarmeORT 2", "Descripcion actualizada del torneo valida", start, end, 32,
            tournament.Organizer, acceptedCount: 0);

        await _repository.UpdateAsync(tournament);

        _context.ChangeTracker.Clear();
        var stored = await _context.Tournaments.Include(t => t.Organizer).SingleAsync();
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
    public async Task Should_LoadOrganizer_When_TournamentIsReadById()
    {
        var organizer = await AddOrganizerAsync();
        var tournament = CreateTournament(organizer, "TORNEO1");
        await _repository.AddAsync(tournament);
        _context.ChangeTracker.Clear();

        var found = await _repository.GetByIdAsync(tournament.Id);

        Assert.IsNotNull(found);
        Assert.IsNotNull(found.Organizer);
        Assert.AreEqual(organizer.Id, found.Organizer.Id);
    }

    [TestMethod]
    public async Task Should_LoadOrganizer_When_TournamentsAreListed()
    {
        var organizer = await AddOrganizerAsync();
        await _repository.AddAsync(CreateTournament(organizer, "TORNEO1"));
        _context.ChangeTracker.Clear();
        var allStatuses = new[] { TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Finished, TournamentStatus.Cancelled };

        var tournaments = await _repository.GetAllAsync(new TournamentFilter(allStatuses));

        Assert.AreEqual(organizer.Id, tournaments.Single().Organizer.Id);
    }

    [TestMethod]
    public async Task Should_PersistRequiredSkills_When_TournamentIsUpdatedWithRequiredSkill()
    {
        var organizer = await AddOrganizerAsync();
        var tournament = CreateTournament(organizer, "TORNEO1");
        await _repository.AddAsync(tournament);
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        _context.Skills.Add(skill);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
        var loaded = await _repository.GetByIdAsync(tournament.Id);
        Assert.IsNotNull(loaded);
        var loadedSkill = await _context.Skills.SingleAsync();
        loaded.AddRequiredSkill(loadedSkill, []);

        await _repository.UpdateAsync(loaded);

        _context.ChangeTracker.Clear();
        var stored = await _repository.GetByIdAsync(tournament.Id);
        Assert.IsNotNull(stored);
        Assert.AreEqual(skill.Id, stored.RequiredSkills.Single().Id);
    }

    [TestMethod]
    public async Task Should_RemoveRequiredSkillLink_When_TournamentIsUpdatedAfterRemoval()
    {
        var organizer = await AddOrganizerAsync();
        var tournament = CreateTournament(organizer, "TORNEO1");
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        tournament.AddRequiredSkill(skill, []);
        await _repository.AddAsync(tournament);
        _context.ChangeTracker.Clear();
        var loaded = await _repository.GetByIdAsync(tournament.Id);
        Assert.IsNotNull(loaded);
        loaded.RemoveRequiredSkill(skill.Id);

        await _repository.UpdateAsync(loaded);

        _context.ChangeTracker.Clear();
        var stored = await _repository.GetByIdAsync(tournament.Id);
        Assert.IsNotNull(stored);
        Assert.IsEmpty(stored.RequiredSkills);
        Assert.AreEqual(1, await _context.Skills.CountAsync());
    }

    [TestMethod]
    public async Task Should_ReturnOnlyTournamentsRequiringSkill_When_RequiredSkillFilterIsGiven()
    {
        var organizer = await AddOrganizerAsync();
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        var requiring = CreateTournament(organizer, "TORNEO1");
        requiring.AddRequiredSkill(skill, []);
        await _repository.AddAsync(requiring);
        await _repository.AddAsync(CreateTournament(organizer, "TORNEO2"));
        _context.ChangeTracker.Clear();
        var allStatuses = new[] { TournamentStatus.Open, TournamentStatus.InProgress, TournamentStatus.Finished, TournamentStatus.Cancelled };

        var tournaments = await _repository.GetAllAsync(new TournamentFilter(allStatuses, requiredSkillId: skill.Id));

        CollectionAssert.AreEqual(new[] { "TORNEO1" }, tournaments.Select(t => t.Code).ToArray());
    }
}
