using DataAccess;
using DataAccess.Migrations;
using DataAccess.Repositories;
using DataAccess.Security;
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
}
