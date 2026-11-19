using DataAccess;
using DataAccess.Repositories;
using Domain.Entities;
using Domain.Enums;
using IDataAccess;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace TestDataAccess;

[TestClass]
public class AuditRepositoryTests
{
    private static readonly DateTime From = new(2026, 10, 23, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime To = new(2026, 10, 23, 10, 0, 0, DateTimeKind.Utc);

    private SqliteConnection _connection = null!;
    private FarmeOrtDbContext _context = null!;
    private AuditRepository _repository = null!;
    private User _actor = null!;

    [TestInitialize]
    public void SetUp()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(_connection).Options;
        _context = new FarmeOrtDbContext(options);
        _context.Database.EnsureCreated();
        _repository = new AuditRepository(_context);
        var (actor, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag", "hashed-value",
            new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(actor);
        _actor = actor;
        _context.Users.Add(_actor);
        _context.SaveChanges();
    }

    [TestCleanup]
    public void TearDown()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private AuditEntry SeedEntry(AuditedEntity entity, Guid entityId, DateTime occurredAt, string description)
    {
        var entry = AuditEntry.Create(entity, entityId, description, _actor, occurredAt);
        _context.AuditEntries.Add(entry);
        _context.SaveChanges();
        return entry;
    }

    [TestMethod]
    public void Should_ReturnEntriesOfEntityWithinInclusiveRangeInOrder_When_FilterIsApplied()
    {
        var tournamentId = Guid.NewGuid();
        var atTo = SeedEntry(AuditedEntity.Tournament, tournamentId, To, "Tournament resumed.");
        var atFrom = SeedEntry(AuditedEntity.Tournament, tournamentId, From, "Tournament suspended.");
        SeedEntry(AuditedEntity.Tournament, tournamentId, From.AddSeconds(-1), "Tournament created.");
        SeedEntry(AuditedEntity.Tournament, tournamentId, To.AddSeconds(1), "Tournament cancelled.");
        SeedEntry(AuditedEntity.Tournament, Guid.NewGuid(), From.AddHours(1), "Other tournament.");
        SeedEntry(AuditedEntity.Skill, tournamentId, From.AddHours(1), "Skill with the same id.");
        _context.ChangeTracker.Clear();

        var entries = _repository.GetAll(new AuditFilter(AuditedEntity.Tournament, tournamentId, From, To));

        CollectionAssert.AreEqual(new[] { atFrom.Id, atTo.Id }, entries.Select(entry => entry.Id).ToArray());
        Assert.AreEqual("anag", entries[0].UserNickname);
        Assert.AreEqual(_actor.Id, entries[0].UserId);
    }

    private static Skill CreateSkill(string code)
    {
        var (skill, _) = Skill.Create(code, $"Skill {code}", "Skill description longer than twenty characters",
            "Meme", 3);
        Assert.IsNotNull(skill);
        return skill;
    }

    [TestMethod]
    public void Should_PersistStagedEntryTogetherWithTheChange_When_TheChangeIsSaved()
    {
        var skill = CreateSkill("STAGED1");
        var entry = AuditEntry.Create(AuditedEntity.Skill, skill.Id, "Skill created.", _actor, From);

        _repository.Stage(entry);
        var beforeSave = _context.AuditEntries.AsNoTracking().Count();
        new SkillRepository(_context).Add(skill);

        _context.ChangeTracker.Clear();
        Assert.AreEqual(0, beforeSave);
        var saved = _context.AuditEntries.AsNoTracking().Single();
        Assert.AreEqual(entry.Id, saved.Id);
        Assert.AreEqual(skill.Id, saved.EntityId);
        Assert.AreEqual(1, _context.Skills.Count());
    }

    [TestMethod]
    public void Should_NotPersistStagedEntry_When_TheChangeFailsToSave()
    {
        var skills = new SkillRepository(_context);
        skills.Add(CreateSkill("REPEATED"));
        var duplicate = CreateSkill("REPEATED");
        _repository.Stage(AuditEntry.Create(AuditedEntity.Skill, duplicate.Id, "Skill created.", _actor, From));

        Assert.ThrowsExactly<DbUpdateException>(() => skills.Add(duplicate));

        _context.ChangeTracker.Clear();
        Assert.AreEqual(0, _context.AuditEntries.Count());
        Assert.AreEqual(1, _context.Skills.Count());
    }

    [TestMethod]
    public void Should_StoreEntityAsTextWithLimitsAndRequiredUser_When_ModelIsBuilt()
    {
        var type = _context.Model.FindEntityType(typeof(AuditEntry))!;

        Assert.AreEqual(typeof(string), type.FindProperty(nameof(AuditEntry.Entity))!.GetProviderClrType());
        Assert.AreEqual(20, type.FindProperty(nameof(AuditEntry.Entity))!.GetMaxLength());
        Assert.AreEqual(500, type.FindProperty(nameof(AuditEntry.Description))!.GetMaxLength());
        Assert.AreEqual(20, type.FindProperty(nameof(AuditEntry.UserNickname))!.GetMaxLength());
        var userKey = type.GetForeignKeys().Single(key => key.PrincipalEntityType.ClrType == typeof(User));
        Assert.AreEqual(nameof(AuditEntry.UserId), userKey.Properties.Single().Name);
        Assert.AreEqual(DeleteBehavior.Restrict, userKey.DeleteBehavior);
    }

    [TestMethod]
    public void Should_ReturnOccurredAtAsUtc_When_EntriesAreReadBack()
    {
        var tournamentId = Guid.NewGuid();
        SeedEntry(AuditedEntity.Tournament, tournamentId, From.AddMinutes(30), "Tournament resumed.");
        _context.ChangeTracker.Clear();

        var entry = _repository.GetAll(new AuditFilter(AuditedEntity.Tournament, tournamentId, From, To)).Single();

        Assert.AreEqual(DateTimeKind.Utc, entry.OccurredAt.Kind);
        Assert.AreEqual(From.AddMinutes(30), entry.OccurredAt);
    }
}
