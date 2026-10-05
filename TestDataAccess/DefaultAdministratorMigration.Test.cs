using DataAccess;
using DataAccess.Migrations;
using DataAccess.Repositories;
using DataAccess.Security;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace TestDataAccess;

[TestClass]
public class DefaultAdministratorMigrationTests
{
    [TestMethod]
    public void Should_CreateDefaultAdministrator_When_MigrationRunsOnEmptyDatabase()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();

        foreach(var operation in new AddDefaultAdministrator().UpOperations.OfType<SqlOperation>())
        {
            context.Database.ExecuteSqlRaw(operation.Sql);
        }

        var administrator = new UserRepository(context).GetByEmail("admin@FarmeOrt.test");
        Assert.IsNotNull(administrator);
        Assert.AreEqual("admin", administrator.Nickname);
        Assert.AreEqual(Role.Administrator, administrator.Role);
        Assert.IsTrue(new PasswordHasher().Verify("admin.FarmeOrt2026", administrator.PasswordHash));
    }

    [TestMethod]
    public void Should_KeepExistingAdministrator_When_SeedMigrationRuns()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        var (existingAdministrator, notification) = User.Create("Ana", "Perez", "ana@example.test", "ana",
            "hashed-value", new DateOnly(1990, 1, 1), Role.Administrator);
        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(existingAdministrator);
        context.Users.Add(existingAdministrator);
        context.SaveChanges();

        foreach(var operation in new AddDefaultAdministrator().UpOperations.OfType<SqlOperation>())
        {
            context.Database.ExecuteSqlRaw(operation.Sql);
        }

        Assert.AreEqual(1, context.Users.Count());
        Assert.IsNull(new UserRepository(context).GetByEmail("admin@FarmeOrt.test"));
    }
}
