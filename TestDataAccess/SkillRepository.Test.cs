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
    public void Should_PersistSkill_When_SkillIsAdded()
    {
        var skill = CreateSkill();

        _repository.Add(skill);

        _context.ChangeTracker.Clear();
        var stored = _context.Skills.Single();
        Assert.AreEqual(skill.Id, stored.Id);
        Assert.AreEqual("SIXSEVEN", stored.Code);
        Assert.AreEqual("Six-Seven", stored.Name);
        Assert.AreEqual("Skill de ejemplo con descripcion suficiente", stored.Description);
        Assert.AreEqual("Meme", stored.Category);
        Assert.AreEqual(3, stored.Difficulty);
        Assert.IsTrue(stored.IsActive);
    }

    [TestMethod]
    public void Should_ReturnTrue_When_CodeIsAlreadyRegistered()
    {
        _repository.Add(CreateSkill("SIXSEVEN"));

        var exists = _repository.ExistsByCode("SIXSEVEN");

        Assert.IsTrue(exists);
    }

    [TestMethod]
    public void Should_ReturnFalse_When_CodeIsNotRegistered()
    {
        _repository.Add(CreateSkill("SIXSEVEN"));

        var exists = _repository.ExistsByCode("OTHERCODE");

        Assert.IsFalse(exists);
    }

    [TestMethod]
    public void Should_ReturnTrue_When_CodeExistsWithDifferentCase()
    {
        _repository.Add(CreateSkill("SIXSEVEN"));

        var exists = _repository.ExistsByCode("sixseven");

        Assert.IsTrue(exists);
    }

    [TestMethod]
    public void Should_ThrowDbUpdateException_When_CodeIsDuplicated()
    {
        _repository.Add(CreateSkill("SIXSEVEN"));
        var duplicated = CreateSkill("SIXSEVEN");

        Assert.ThrowsExactly<DbUpdateException>(() => _repository.Add(duplicated));
    }

    [TestMethod]
    public void Should_ReturnAllSkillsOrderedByCode_When_NoFiltersAreGiven()
    {
        _repository.Add(CreateSkill("ZULU1"));
        _repository.Add(CreateSkill("ALPHA"));
        _repository.Add(CreateSkill("MIKE1"));

        var skills = _repository.GetAll(new SkillFilter(null, null, null, null));

        CollectionAssert.AreEqual(new[] { "ALPHA", "MIKE1", "ZULU1" }, skills.Select(s => s.Code).ToArray());
    }

    [TestMethod]
    public void Should_ReturnSkillsWhoseNameContainsText_When_NameFilterIsGiven()
    {
        _repository.Add(CreateSkill("SIXSEVEN", name: "Six-Seven"));
        _repository.Add(CreateSkill("DANCE", name: "Dance"));

        var skills = _repository.GetAll(new SkillFilter("X-SEV", null, null, null));

        CollectionAssert.AreEqual(new[] { "SIXSEVEN" }, skills.Select(s => s.Code).ToArray());
    }

    [TestMethod]
    public void Should_ReturnSkillsOfCategory_When_CategoryFilterIsGiven()
    {
        _repository.Add(CreateSkill("SIXSEVEN", category: "Meme"));
        _repository.Add(CreateSkill("DANCE", category: "Movement"));

        var skills = _repository.GetAll(new SkillFilter(null, "meme", null, null));

        CollectionAssert.AreEqual(new[] { "SIXSEVEN" }, skills.Select(s => s.Code).ToArray());
    }

    [TestMethod]
    public void Should_ReturnSkillsOfDifficulty_When_DifficultyFilterIsGiven()
    {
        _repository.Add(CreateSkill("SIXSEVEN", difficulty: 3));
        _repository.Add(CreateSkill("DANCE", difficulty: 5));

        var skills = _repository.GetAll(new SkillFilter(null, null, 5, null));

        CollectionAssert.AreEqual(new[] { "DANCE" }, skills.Select(s => s.Code).ToArray());
    }

    [TestMethod]
    public void Should_ReturnSkillsByActiveState_When_IsActiveFilterIsGiven()
    {
        var inactive = CreateSkill("DANCE");
        _repository.Add(CreateSkill("SIXSEVEN"));
        _repository.Add(inactive);
        _context.Entry(inactive).Property(skill => skill.IsActive).CurrentValue = false;
        _context.SaveChanges();

        var active = _repository.GetAll(new SkillFilter(null, null, null, true));
        var inactives = _repository.GetAll(new SkillFilter(null, null, null, false));

        CollectionAssert.AreEqual(new[] { "SIXSEVEN" }, active.Select(s => s.Code).ToArray());
        CollectionAssert.AreEqual(new[] { "DANCE" }, inactives.Select(s => s.Code).ToArray());
    }

    [TestMethod]
    public void Should_IgnoreTextFilters_When_NameAndCategoryAreBlank()
    {
        _repository.Add(CreateSkill("SIXSEVEN"));
        _repository.Add(CreateSkill("DANCE"));

        var skills = _repository.GetAll(new SkillFilter("   ", string.Empty, null, null));

        CollectionAssert.AreEqual(new[] { "DANCE", "SIXSEVEN" }, skills.Select(s => s.Code).ToArray());
    }

    [TestMethod]
    public void Should_ReturnOnlySkillsMatchingEveryFilter_When_SeveralFiltersAreGiven()
    {
        _repository.Add(CreateSkill("SIXSEVEN", "Six-Seven", "Meme", 3));
        _repository.Add(CreateSkill("SIXTWO", "Six-Two", "Meme", 5));
        _repository.Add(CreateSkill("SIXDANCE", "Six-Dance", "Movement", 3));

        var skills = _repository.GetAll(new SkillFilter("six", "Meme", 3, true));

        CollectionAssert.AreEqual(new[] { "SIXSEVEN" }, skills.Select(s => s.Code).ToArray());
    }

    [TestMethod]
    public void Should_ReturnSkill_When_IdExists()
    {
        var skill = CreateSkill("SIXSEVEN");
        _repository.Add(skill);
        _context.ChangeTracker.Clear();

        var found = _repository.GetById(skill.Id);

        Assert.IsNotNull(found);
        Assert.AreEqual("SIXSEVEN", found.Code);
    }

    [TestMethod]
    public void Should_ReturnNull_When_IdDoesNotExist()
    {
        _repository.Add(CreateSkill("SIXSEVEN"));

        var found = _repository.GetById(Guid.NewGuid());

        Assert.IsNull(found);
    }

    [TestMethod]
    public void Should_PersistChanges_When_SkillIsUpdated()
    {
        _repository.Add(CreateSkill());
        _context.ChangeTracker.Clear();
        var skill = _repository.GetById(_context.Skills.Single().Id);
        Assert.IsNotNull(skill);
        skill.Update("Six-Seven 2", "Descripcion actualizada de la skill", "Dance", 4, false);

        _repository.Update(skill);

        _context.ChangeTracker.Clear();
        var stored = _context.Skills.Single();
        Assert.AreEqual("SIXSEVEN", stored.Code);
        Assert.AreEqual("Six-Seven 2", stored.Name);
        Assert.AreEqual("Descripcion actualizada de la skill", stored.Description);
        Assert.AreEqual("Dance", stored.Category);
        Assert.AreEqual(4, stored.Difficulty);
        Assert.IsFalse(stored.IsActive);
    }
}
