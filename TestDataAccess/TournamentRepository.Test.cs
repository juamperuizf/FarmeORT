using DataAccess;
using DataAccess.Repositories;
using Domain.Entities;
using Domain.Enums;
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

    private static Tournament CreateTournament(User organizer, string code = "TORNEO1")
    {
        var (tournament, _) = Tournament.Create(code, "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16,
            organizer);
        Assert.IsNotNull(tournament);
        return tournament;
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
}
