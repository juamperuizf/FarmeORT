using DataAccess;
using DataAccess.Repositories;
using Domain.Entities;
using Domain.Enums;
using IDataAccess;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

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

    private static User CreateUser(string nickname, int elo, Role role = Role.Player)
    {
        var user = User.Create("Ana", "Gomez", $"{nickname}@mail.com", nickname, "hashed-value",
            new DateOnly(1990, 1, 1), role).User;
        Assert.IsNotNull(user);
        Assert.IsFalse(user.UpdateElo(elo).HasErrors);
        return user;
    }
}
