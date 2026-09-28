using DataAccess;
using DataAccess.Repositories;
using Domain.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace TestDataAccess;

[TestClass]
public class SkillRepositoryTests
{
    private SqliteConnection _connection = null!;
    private FarmeOrtDbContext _context = null!;
    private SkillRepository _repository = null!;

    [TestInitialize]
    public void SetUp()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(_connection).Options;
        _context = new FarmeOrtDbContext(options);
        _context.Database.EnsureCreated();
        _repository = new SkillRepository(_context);
    }

    [TestCleanup]
    public void TearDown()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private static Skill CreateSkill(string code = "SIXSEVEN")
    {
        var (skill, _) = Skill.Create(code, "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        return skill;
    }

    [TestMethod]
    public async Task Should_PersistSkill_When_SkillIsAdded()
    {
        var skill = CreateSkill();

        await _repository.AddAsync(skill);

        _context.ChangeTracker.Clear();
        var stored = await _context.Skills.SingleAsync();
        Assert.AreEqual(skill.Id, stored.Id);
        Assert.AreEqual("SIXSEVEN", stored.Code);
        Assert.AreEqual("Six-Seven", stored.Name);
        Assert.AreEqual("Skill de ejemplo con descripcion suficiente", stored.Description);
        Assert.AreEqual("Meme", stored.Category);
        Assert.AreEqual(3, stored.Difficulty);
        Assert.IsTrue(stored.IsActive);
    }

    [TestMethod]
    public async Task Should_ReturnTrue_When_CodeIsAlreadyRegistered()
    {
        await _repository.AddAsync(CreateSkill("SIXSEVEN"));

        var exists = await _repository.ExistsByCodeAsync("SIXSEVEN");

        Assert.IsTrue(exists);
    }

    [TestMethod]
    public async Task Should_ReturnFalse_When_CodeIsNotRegistered()
    {
        await _repository.AddAsync(CreateSkill("SIXSEVEN"));

        var exists = await _repository.ExistsByCodeAsync("OTHERCODE");

        Assert.IsFalse(exists);
    }

    [TestMethod]
    public async Task Should_ReturnTrue_When_CodeExistsWithDifferentCase()
    {
        await _repository.AddAsync(CreateSkill("SIXSEVEN"));

        var exists = await _repository.ExistsByCodeAsync("sixseven");

        Assert.IsTrue(exists);
    }

    [TestMethod]
    public async Task Should_ThrowDbUpdateException_When_CodeIsDuplicated()
    {
        await _repository.AddAsync(CreateSkill("SIXSEVEN"));
        var duplicated = CreateSkill("SIXSEVEN");

        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => _repository.AddAsync(duplicated));
    }
}
