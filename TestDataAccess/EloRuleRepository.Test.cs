using DataAccess;
using DataAccess.Repositories;
using Domain.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace TestDataAccess;

[TestClass]
public class EloRuleRepositoryTests
{
    private SqliteConnection _connection = null!;
    private FarmeOrtDbContext _context = null!;
    private EloRuleRepository _repository = null!;

    [TestInitialize]
    public void SetUp()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(_connection).Options;
        _context = new FarmeOrtDbContext(options);
        _context.Database.EnsureCreated();
        _repository = new EloRuleRepository(_context);
    }

    [TestCleanup]
    public void TearDown()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private static EloRule CreateRule(string name = "Intensiva", int kFactor = 48)
    {
        var (rule, _) = EloRule.Create(name, kFactor);
        Assert.IsNotNull(rule);
        return rule;
    }

    [TestMethod]
    public void Should_PersistRule_When_RuleIsAdded()
    {
        var rule = CreateRule();

        _repository.Add(rule);

        _context.ChangeTracker.Clear();
        var stored = _repository.GetById(rule.Id);
        Assert.IsNotNull(stored);
        Assert.AreEqual("Intensiva", stored.Name);
        Assert.AreEqual(48, stored.KFactor);
    }

    [TestMethod]
    public void Should_FindRuleByNameIgnoringCase_When_CheckingNameExistence()
    {
        _repository.Add(CreateRule("Intensiva"));

        Assert.IsTrue(_repository.ExistsByName("INTENSIVA"));
        Assert.IsTrue(_repository.ExistsByName("intensiva"));
        Assert.IsFalse(_repository.ExistsByName("Intensiva 2"));
    }
}
