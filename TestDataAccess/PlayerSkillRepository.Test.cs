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

    private static User CreatePlayer(string email = "bruno@mail.com", string nickname = "brunop")
    {
        var (player, _) = User.Create("Bruno", "Perez", email, nickname,
            "hashed-value", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(player);
        return player;
    }

    private static Skill CreateSkill()
    {
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        return skill;
    }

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
        var player = CreatePlayer();
        var skill = CreateSkill();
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

    [TestMethod]
    public async Task Should_ReturnOnlyPlayersDeclarationsIncludingInactiveSkills_When_QueryingRepertoire()
    {
        var player = CreatePlayer();
        var otherPlayer = CreatePlayer("other@mail.com", "otherp");
        var skill = CreateSkill();
        _context.Users.AddRange(player, otherPlayer);
        _context.Skills.Add(skill);
        await _context.SaveChangesAsync();
        var (declaration, _) = PlayerSkill.Create(player, skill, 4, new DateOnly(2026, 9, 29));
        var (otherDeclaration, _) = PlayerSkill.Create(otherPlayer, skill, 2, new DateOnly(2026, 9, 28));
        Assert.IsNotNull(declaration);
        Assert.IsNotNull(otherDeclaration);
        await _repository.AddAsync(declaration);
        await _repository.AddAsync(otherDeclaration);
        skill.Deactivate();
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var repertoire = await _repository.GetByPlayerIdAsync(player.Id);

        Assert.HasCount(1, repertoire);
        Assert.AreEqual(skill.Id, repertoire[0].Skill.Id);
        Assert.IsFalse(repertoire[0].Skill.IsActive);
        Assert.AreEqual(4, repertoire[0].MasteryLevel);
        Assert.AreEqual(new DateOnly(2026, 9, 29), repertoire[0].DeclaredAt);
    }
}
