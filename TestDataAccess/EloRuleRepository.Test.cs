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

    [TestMethod]
    public void Should_IgnoreTheExcludedRule_When_CheckingNameExistenceForAnUpdate()
    {
        var intensive = CreateRule("Intensiva");
        var slow = CreateRule("Pausada", 8);
        _repository.Add(intensive);
        _repository.Add(slow);

        Assert.IsFalse(_repository.ExistsByNameExcluding("INTENSIVA", intensive.Id));
        Assert.IsTrue(_repository.ExistsByNameExcluding("intensiva", slow.Id));
        Assert.IsFalse(_repository.ExistsByNameExcluding("Nueva", slow.Id));
    }

    [TestMethod]
    public void Should_ReturnRulesOrderedByName_When_GettingAll()
    {
        _repository.Add(CreateRule("Zeta rapida", 64));
        _repository.Add(CreateRule("Alfa lenta", 8));

        var rules = _repository.GetAll();

        CollectionAssert.AreEqual(new[] { "Alfa lenta", "Zeta rapida" },
            rules.Select(rule => rule.Name).Where(name => name != EloRule.StandardName).ToArray());
    }

    [TestMethod]
    public void Should_PersistChanges_When_RuleIsUpdated()
    {
        var rule = CreateRule();
        _repository.Add(rule);
        rule.Update("Torneo largo", 16);

        _repository.Update(rule);

        _context.ChangeTracker.Clear();
        var stored = _repository.GetById(rule.Id);
        Assert.IsNotNull(stored);
        Assert.AreEqual("Torneo largo", stored.Name);
        Assert.AreEqual(16, stored.KFactor);
    }

    [TestMethod]
    public void Should_ProvideStandardRule_When_DatabaseIsCreated()
    {
        var standard = _repository.GetById(EloRule.StandardId);

        Assert.IsNotNull(standard);
        Assert.AreEqual("Estándar", standard.Name);
        Assert.AreEqual(32, standard.KFactor);
    }

    [TestMethod]
    public void Should_RejectSecondRuleWithTheSameName_When_RulesAreStored()
    {
        _repository.Add(CreateRule("Intensiva"));

        Assert.ThrowsExactly<DbUpdateException>(() => _repository.Add(CreateRule("Intensiva", 16)));
    }
}
