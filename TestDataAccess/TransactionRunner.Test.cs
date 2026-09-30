using System.Data;
using DataAccess;
using DataAccess.Repositories;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace TestDataAccess;

[TestClass]
public class TransactionRunnerTests
{
    private SqliteConnection _connection = null!;
    private FarmeOrtDbContext _context = null!;

    [TestInitialize]
    public void SetUp()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _context = new FarmeOrtDbContext(new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(_connection).Options);
        _context.Database.EnsureCreated();
    }

    [TestCleanup]
    public void TearDown()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private static User CreateUser()
    {
        var (user, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag", "hashed-value",
            new DateOnly(1990, 1, 1), Role.Player);
        Assert.IsNotNull(user);
        return user;
    }

    [TestMethod]
    public async Task Should_RollBackSavedChanges_When_TransactionalOperationFails()
    {
        var runner = new TransactionRunner(_context);
        var repository = new UserRepository(_context);
        var attempts = 0;

        await Assert.ThrowsAsync<InvalidOperationException>(() => runner.ExecuteAsync<int>(async () =>
        {
            attempts++;
            await repository.AddAsync(CreateUser());
            throw new InvalidOperationException("Simulated operation failure.");
        }));

        _context.ChangeTracker.Clear();
        Assert.AreEqual(0, await _context.Users.CountAsync());
        Assert.AreEqual(1, attempts);
        Assert.IsNull(_context.Database.CurrentTransaction);
    }

    [TestMethod]
    public async Task Should_CommitAndReturnResult_When_TransactionalOperationSucceeds()
    {
        var runner = new TransactionRunner(_context);
        var repository = new UserRepository(_context);
        var player = CreateUser();

        var result = await runner.ExecuteAsync(async () =>
        {
            Assert.IsNotNull(_context.Database.CurrentTransaction);
            Assert.AreEqual(IsolationLevel.Serializable, _context.Database.CurrentTransaction.GetDbTransaction().IsolationLevel);
            await repository.AddAsync(player);
            return player.Id;
        });

        _context.ChangeTracker.Clear();
        Assert.AreEqual(player.Id, result);
        Assert.AreEqual(player.Id, (await _context.Users.SingleAsync()).Id);
        Assert.IsNull(_context.Database.CurrentTransaction);
    }
}
