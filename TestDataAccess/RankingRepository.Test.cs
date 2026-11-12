using DataAccess;
using DataAccess.Repositories;
using Domain.Battles;
using Domain.Entities;
using Domain.Enums;
using Domain.Matchmaking;
using IDataAccess;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace TestDataAccess;

[TestClass]
public class RankingRepositoryTests
{
    [TestMethod]
    public void Should_OrderByEloDescendingThenNickname_When_StandingsAreRead()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        context.Users.AddRange(CreateUser("zeta", 1200), CreateUser("alpha", 1200), CreateUser("beta", 1300),
            CreateUser("gamma", 1100));
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var repository = new RankingRepository(context);

        var standings = repository.GetStandings(new RankingFilter(10));

        CollectionAssert.AreEqual(new[] { "beta", "alpha", "zeta", "gamma" },
            standings.Select(standing => standing.Nickname).ToArray());
        CollectionAssert.AreEqual(new[] { 1300, 1200, 1200, 1100 },
            standings.Select(standing => standing.Elo).ToArray());
        Assert.IsTrue(standings.All(standing => standing.Wins == 0 && standing.Losses == 0));
    }

    [TestMethod]
    public void Should_ReturnOnlyTopPlayers_When_TopIsSmallerThanPlayerCount()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        context.Users.AddRange(CreateUser("zeta", 1200), CreateUser("alpha", 1200), CreateUser("beta", 1300),
            CreateUser("gamma", 1100));
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var repository = new RankingRepository(context);

        var standings = repository.GetStandings(new RankingFilter(2));

        CollectionAssert.AreEqual(new[] { "beta", "alpha" }, standings.Select(standing => standing.Nickname).ToArray());
    }

    [TestMethod]
    public void Should_ExcludeInactiveUsersAndNonPlayers_When_StandingsAreRead()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        var deleted = CreateUser("deleted", 1500);
        deleted.Deactivate();
        context.Users.AddRange(CreateUser("alpha", 1200), CreateUser("organizer", 1600, Role.Organizer),
            CreateUser("admin", 1700, Role.Administrator), deleted);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var repository = new RankingRepository(context);

        var standings = repository.GetStandings(new RankingFilter(10));

        CollectionAssert.AreEqual(new[] { "alpha" }, standings.Select(standing => standing.Nickname).ToArray());
    }

    [TestMethod]
    public void Should_CountWinsAndLossesOfFinishedBattles_When_StandingsAreRead()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        var players = CreatePlayers("player", 1300, 1250, 1200, 1150);
        SeedTournament(context, "TORNEO1", players);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var repository = new RankingRepository(context);

        var standings = repository.GetStandings(new RankingFilter(10));

        CollectionAssert.AreEqual(new[] { "player1", "player2", "player3", "player4" },
            standings.Select(standing => standing.Nickname).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 1, 0, 0 }, standings.Select(standing => standing.Wins).ToArray());
        CollectionAssert.AreEqual(new[] { 0, 0, 1, 1 }, standings.Select(standing => standing.Losses).ToArray());
    }

    private static List<User> CreatePlayers(string prefix, params int[] elos)
    {
        return elos.Select((elo, index) => CreateUser($"{prefix}{index + 1}", elo)).ToList();
    }

    [TestMethod]
    public void Should_CountGlobalWinsAndLosses_When_TournamentIdIsGiven()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        var shared = CreateUser("shared", 1300);
        var firstTournamentId = SeedTournament(context, "TORNEO1", [shared, .. CreatePlayers("first", 1250, 1200, 1150)]);
        SeedTournament(context, "TORNEO2", [shared, .. CreatePlayers("second", 1240, 1190, 1140)]);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var repository = new RankingRepository(context);

        var scoped = repository.GetStandings(new RankingFilter(10, firstTournamentId));
        var global = repository.GetStandings(new RankingFilter(10));

        CollectionAssert.AreEqual(new[] { "shared", "first1", "first2", "first3" },
            scoped.Select(standing => standing.Nickname).ToArray());
        CollectionAssert.AreEqual(new[] { 2, 1, 0, 0 }, scoped.Select(standing => standing.Wins).ToArray());
        CollectionAssert.AreEqual(new[] { 0, 0, 1, 1 }, scoped.Select(standing => standing.Losses).ToArray());
        Assert.AreEqual(2, global.Single(standing => standing.Nickname == "shared").Wins);
        Assert.HasCount(7, global);
    }

    [TestMethod]
    public void Should_ExcludePlayersWithCancelledEnrollment_When_TournamentIdIsGiven()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        var organizer = CreateUser("organizer", 1200, Role.Organizer);
        var tournament = Tournament.Create("TORNEO1", "Copa FarmeORT", "Tournament description for a ranking",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(14), 4, organizer, EloRule.StandardId).Tournament!;
        var players = CreatePlayers("player", 1300, 1250, 1200, 1150);
        var enrollments = players.Select(player => Enrollment.Create(player, tournament, DateTime.UtcNow,
            false, tournament.Enrollments.Count, []).Enrollment!).ToList();
        Assert.IsFalse(enrollments[3].Cancel().HasErrors);
        context.Tournaments.Add(tournament);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var repository = new RankingRepository(context);

        var scoped = repository.GetStandings(new RankingFilter(10, tournament.Id));
        var global = repository.GetStandings(new RankingFilter(10));

        CollectionAssert.AreEqual(new[] { "player1", "player2", "player3" },
            scoped.Select(standing => standing.Nickname).ToArray());
        Assert.HasCount(4, global);
    }

    private static Guid SeedTournament(FarmeOrtDbContext context, string code, IReadOnlyList<User> players)
    {
        var organizer = CreateUser($"{code.ToLowerInvariant()}organizer", 1200, Role.Organizer);
        var tournament = Tournament.Create(code, "Copa FarmeORT", "Tournament description for a ranking",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(14), 4, organizer, EloRule.StandardId).Tournament!;
        var enrollments = players.Select(player => Enrollment.Create(player, tournament, DateTime.UtcNow,
            false, tournament.Enrollments.Count, []).Enrollment!).ToList();
        var selector = new Mock<IRandomPlayerSelector>();
        selector.Setup(random => random.Select(It.IsAny<User>(), It.IsAny<User>()))
            .Returns((User first, User _) => first);
        var firstRound = tournament.GenerateRound(players, new EloDescendingPairing(), selector.Object).Round!;
        foreach(var battle in firstRound.Battles)
        {
            Assert.IsFalse(battle.Resolve(battle.PlayerA.Id, "The opponent did not appear for the battle.",
                16, -16).HasErrors);
            var loserEnrollment = enrollments.Single(enrollment => enrollment.Player.Id == battle.PlayerB.Id);
            Assert.IsFalse(loserEnrollment.Eliminate().HasErrors);
        }

        var winners = firstRound.Battles.Select(battle => battle.PlayerA).ToList();
        var secondRound = tournament.GenerateRound(winners, new EloDescendingPairing(), selector.Object).Round!;
        context.Rounds.AddRange(firstRound, secondRound);
        context.Enrollments.AddRange(enrollments);
        return tournament.Id;
    }

    private static User CreateUser(string nickname, int elo, Role role = Role.Player)
    {
        var user = User.Create("Ana", "Gomez", $"{nickname}@mail.com", nickname, "hashed-value",
            new DateOnly(1990, 1, 1), role).User;
        Assert.IsNotNull(user);
        Assert.IsFalse(user.UpdateElo(elo).HasErrors);
        return user;
    }
}
