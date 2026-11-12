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
    public void Should_PersistDeclarationWithCompositeKey_When_Added()
    {
        var player = CreatePlayer();
        var skill = CreateSkill();
        _context.Users.Add(player);
        _context.Skills.Add(skill);
        _context.SaveChanges();
        var (declaration, _) = PlayerSkill.Create(player, skill, 4, new DateOnly(2026, 9, 29));
        Assert.IsNotNull(declaration);

        _repository.Add(declaration);

        _context.ChangeTracker.Clear();
        var stored = _context.PlayerSkills.Find(player.Id, skill.Id);
        Assert.IsNotNull(stored);
        Assert.AreEqual(player.Id, stored.PlayerId);
        Assert.AreEqual(skill.Id, stored.SkillId);
        Assert.AreEqual(4, stored.MasteryLevel);
        Assert.AreEqual(new DateOnly(2026, 9, 29), stored.DeclaredAt);
    }

    [TestMethod]
    public void Should_ReturnOnlyPlayersDeclarationsIncludingInactiveSkills_When_QueryingRepertoire()
    {
        var player = CreatePlayer();
        var otherPlayer = CreatePlayer("other@mail.com", "otherp");
        var skill = CreateSkill();
        _context.Users.AddRange(player, otherPlayer);
        _context.Skills.Add(skill);
        _context.SaveChanges();
        var (declaration, _) = PlayerSkill.Create(player, skill, 4, new DateOnly(2026, 9, 29));
        var (otherDeclaration, _) = PlayerSkill.Create(otherPlayer, skill, 2, new DateOnly(2026, 9, 28));
        Assert.IsNotNull(declaration);
        Assert.IsNotNull(otherDeclaration);
        _repository.Add(declaration);
        _repository.Add(otherDeclaration);
        skill.Deactivate();
        _context.SaveChanges();
        _context.ChangeTracker.Clear();

        var repertoire = _repository.GetByPlayerId(player.Id);

        Assert.HasCount(1, repertoire);
        Assert.AreEqual(skill.Id, repertoire[0].Skill.Id);
        Assert.IsFalse(repertoire[0].Skill.IsActive);
        Assert.AreEqual(4, repertoire[0].MasteryLevel);
        Assert.AreEqual(new DateOnly(2026, 9, 29), repertoire[0].DeclaredAt);
    }

    [TestMethod]
    public void Should_ReturnTrueOnlyForExistingPlayerSkillPair_When_CheckingExistence()
    {
        var player = CreatePlayer();
        var otherPlayer = CreatePlayer("other@mail.com", "otherp");
        var skill = CreateSkill();
        _context.Users.AddRange(player, otherPlayer);
        _context.Skills.Add(skill);
        _context.SaveChanges();
        var (declaration, _) = PlayerSkill.Create(player, skill, 4, new DateOnly(2026, 9, 29));
        Assert.IsNotNull(declaration);
        _repository.Add(declaration);
        _context.ChangeTracker.Clear();

        Assert.IsTrue(_repository.Exists(player.Id, skill.Id));
        Assert.IsFalse(_repository.Exists(otherPlayer.Id, skill.Id));
        Assert.IsFalse(_repository.Exists(player.Id, Guid.NewGuid()));
    }

    [TestMethod]
    public void Should_RejectDuplicateDeclaration_When_CompositeKeyAlreadyExists()
    {
        var player = CreatePlayer();
        var skill = CreateSkill();
        _context.Users.Add(player);
        _context.Skills.Add(skill);
        _context.SaveChanges();
        var (first, _) = PlayerSkill.Create(player, skill, 4, new DateOnly(2026, 9, 29));
        Assert.IsNotNull(first);
        _repository.Add(first);
        _context.ChangeTracker.Clear();
        var storedPlayer = _context.Users.Single(user => user.Id == player.Id);
        var storedSkill = _context.Skills.Single(value => value.Id == skill.Id);
        var (duplicate, _) = PlayerSkill.Create(storedPlayer, storedSkill, 5, new DateOnly(2026, 9, 30));
        Assert.IsNotNull(duplicate);

        Assert.ThrowsExactly<DbUpdateException>(() => _repository.Add(duplicate));
    }

    [TestMethod]
    public void Should_RemoveOnlyOwnDeclarationAndKeepSkill_When_DeclarationIsRemoved()
    {
        var player = CreatePlayer();
        var otherPlayer = CreatePlayer("other@mail.com", "otherp");
        var skill = CreateSkill();
        _context.Users.AddRange(player, otherPlayer);
        _context.Skills.Add(skill);
        var (declaration, _) = PlayerSkill.Create(player, skill, 4, new DateOnly(2026, 9, 29));
        var (otherDeclaration, _) = PlayerSkill.Create(otherPlayer, skill, 2, new DateOnly(2026, 9, 28));
        Assert.IsNotNull(declaration);
        Assert.IsNotNull(otherDeclaration);
        _context.PlayerSkills.AddRange(declaration, otherDeclaration);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
        var stored = _repository.GetByPlayerAndSkill(player.Id, skill.Id);
        Assert.IsNotNull(stored);

        _repository.Remove(stored);
        _context.ChangeTracker.Clear();

        Assert.IsNull(_repository.GetByPlayerAndSkill(player.Id, skill.Id));
        Assert.IsNotNull(_repository.GetByPlayerAndSkill(otherPlayer.Id, skill.Id));
        Assert.IsNotNull(_context.Skills.Find(skill.Id));
        Assert.AreEqual(2, _context.Users.Count());
        Assert.AreEqual(1, _context.PlayerSkills.Count());
    }

    [TestMethod]
    public void Should_ReturnNull_When_PlayerSkillPairDoesNotExist()
    {
        Assert.IsNull(_repository.GetByPlayerAndSkill(Guid.NewGuid(), Guid.NewGuid()));
    }
}
