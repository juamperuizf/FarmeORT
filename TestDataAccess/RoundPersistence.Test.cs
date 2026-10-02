using DataAccess;
using DataAccess.Randomization;
using DataAccess.Repositories;
using Domain.Entities;
using Domain.Enums;
using Domain.Matchmaking;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace TestDataAccess;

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
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, organizer);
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
