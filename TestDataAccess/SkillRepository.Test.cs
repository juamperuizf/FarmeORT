using DataAccess;
using DataAccess.Repositories;
using Domain.Entities;
using IDataAccess;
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

    private static Skill CreateSkill(string code = "SIXSEVEN", string name = "Six-Seven",
        string category = "Meme", int difficulty = 3)
    {
        var (skill, _) = Skill.Create(code, name, "Skill de ejemplo con descripcion suficiente", category, difficulty);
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

    [TestMethod]
    public async Task Should_ReturnAllSkillsOrderedByCode_When_NoFiltersAreGiven()
    {
        await _repository.AddAsync(CreateSkill("ZULU1"));
        await _repository.AddAsync(CreateSkill("ALPHA"));
        await _repository.AddAsync(CreateSkill("MIKE1"));

        var skills = await _repository.GetAllAsync(new SkillFilter(null, null, null, null));

        CollectionAssert.AreEqual(new[] { "ALPHA", "MIKE1", "ZULU1" }, skills.Select(s => s.Code).ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnSkillsWhoseNameContainsText_When_NameFilterIsGiven()
    {
        await _repository.AddAsync(CreateSkill("SIXSEVEN", name: "Six-Seven"));
        await _repository.AddAsync(CreateSkill("DANCE", name: "Dance"));

        var skills = await _repository.GetAllAsync(new SkillFilter("X-SEV", null, null, null));

        CollectionAssert.AreEqual(new[] { "SIXSEVEN" }, skills.Select(s => s.Code).ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnSkillsOfCategory_When_CategoryFilterIsGiven()
    {
        await _repository.AddAsync(CreateSkill("SIXSEVEN", category: "Meme"));
        await _repository.AddAsync(CreateSkill("DANCE", category: "Movement"));

        var skills = await _repository.GetAllAsync(new SkillFilter(null, "meme", null, null));

        CollectionAssert.AreEqual(new[] { "SIXSEVEN" }, skills.Select(s => s.Code).ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnSkillsOfDifficulty_When_DifficultyFilterIsGiven()
    {
        await _repository.AddAsync(CreateSkill("SIXSEVEN", difficulty: 3));
        await _repository.AddAsync(CreateSkill("DANCE", difficulty: 5));

        var skills = await _repository.GetAllAsync(new SkillFilter(null, null, 5, null));

        CollectionAssert.AreEqual(new[] { "DANCE" }, skills.Select(s => s.Code).ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnSkillsByActiveState_When_IsActiveFilterIsGiven()
    {
        var inactive = CreateSkill("DANCE");
        await _repository.AddAsync(CreateSkill("SIXSEVEN"));
        await _repository.AddAsync(inactive);
        _context.Entry(inactive).Property(skill => skill.IsActive).CurrentValue = false;
        await _context.SaveChangesAsync();

        var active = await _repository.GetAllAsync(new SkillFilter(null, null, null, true));
        var inactives = await _repository.GetAllAsync(new SkillFilter(null, null, null, false));

        CollectionAssert.AreEqual(new[] { "SIXSEVEN" }, active.Select(s => s.Code).ToArray());
        CollectionAssert.AreEqual(new[] { "DANCE" }, inactives.Select(s => s.Code).ToArray());
    }

    [TestMethod]
    public async Task Should_IgnoreTextFilters_When_NameAndCategoryAreBlank()
    {
        await _repository.AddAsync(CreateSkill("SIXSEVEN"));
        await _repository.AddAsync(CreateSkill("DANCE"));

        var skills = await _repository.GetAllAsync(new SkillFilter("   ", string.Empty, null, null));

        CollectionAssert.AreEqual(new[] { "DANCE", "SIXSEVEN" }, skills.Select(s => s.Code).ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnOnlySkillsMatchingEveryFilter_When_SeveralFiltersAreGiven()
    {
        await _repository.AddAsync(CreateSkill("SIXSEVEN", "Six-Seven", "Meme", 3));
        await _repository.AddAsync(CreateSkill("SIXTWO", "Six-Two", "Meme", 5));
        await _repository.AddAsync(CreateSkill("SIXDANCE", "Six-Dance", "Movement", 3));

        var skills = await _repository.GetAllAsync(new SkillFilter("six", "Meme", 3, true));

        CollectionAssert.AreEqual(new[] { "SIXSEVEN" }, skills.Select(s => s.Code).ToArray());
    }

    [TestMethod]
    public async Task Should_ReturnSkill_When_IdExists()
    {
        var skill = CreateSkill("SIXSEVEN");
        await _repository.AddAsync(skill);
        _context.ChangeTracker.Clear();

        var found = await _repository.GetByIdAsync(skill.Id);

        Assert.IsNotNull(found);
        Assert.AreEqual("SIXSEVEN", found.Code);
    }

    [TestMethod]
    public async Task Should_ReturnNull_When_IdDoesNotExist()
    {
        await _repository.AddAsync(CreateSkill("SIXSEVEN"));

        var found = await _repository.GetByIdAsync(Guid.NewGuid());

        Assert.IsNull(found);
    }

    [TestMethod]
    public async Task Should_PersistChanges_When_SkillIsUpdated()
    {
        await _repository.AddAsync(CreateSkill());
        _context.ChangeTracker.Clear();
        var skill = await _repository.GetByIdAsync(_context.Skills.Single().Id);
        Assert.IsNotNull(skill);
        skill.Update("Six-Seven 2", "Descripcion actualizada de la skill", "Dance", 4);
        skill.Deactivate();

        await _repository.UpdateAsync(skill);

        _context.ChangeTracker.Clear();
        var stored = await _context.Skills.SingleAsync();
        Assert.AreEqual("SIXSEVEN", stored.Code);
        Assert.AreEqual("Six-Seven 2", stored.Name);
        Assert.AreEqual("Descripcion actualizada de la skill", stored.Description);
        Assert.AreEqual("Dance", stored.Category);
        Assert.AreEqual(4, stored.Difficulty);
        Assert.IsFalse(stored.IsActive);
    }
}
