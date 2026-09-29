using DataAccess;
using DataAccess.Repositories;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace TestDataAccess;

[TestClass]
public class PlayerSkillRepositoryTests
{
    private SqliteConnection _connection = null!;
    private FarmeOrtDbContext _context = null!;
    private PlayerSkillRepository _repository = null!;

    [TestInitialize]
    public void SetUp()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(_connection).Options;
        _context = new FarmeOrtDbContext(options);
        _context.Database.EnsureCreated();
        _repository = new PlayerSkillRepository(_context);
    }

    [TestCleanup]
    public void TearDown()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [TestMethod]
    public async Task Should_PersistDeclarationWithCompositeKey_When_Added()
    {
        var (player, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashed-value", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(player);
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        _context.Users.Add(player);
        _context.Skills.Add(skill);
        await _context.SaveChangesAsync();
        var (declaration, _) = PlayerSkill.Create(player, skill, 4, new DateOnly(2026, 9, 29));
        Assert.IsNotNull(declaration);

        await _repository.AddAsync(declaration);

        _context.ChangeTracker.Clear();
        var stored = await _context.PlayerSkills.FindAsync(player.Id, skill.Id);
        Assert.IsNotNull(stored);
        Assert.AreEqual(player.Id, stored.PlayerId);
        Assert.AreEqual(skill.Id, stored.SkillId);
        Assert.AreEqual(4, stored.MasteryLevel);
        Assert.AreEqual(new DateOnly(2026, 9, 29), stored.DeclaredAt);
    }
}
