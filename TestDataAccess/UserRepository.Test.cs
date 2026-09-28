using DataAccess;
using DataAccess.Repositories;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace TestDataAccess;

[TestClass]
public class UserRepositoryTests
{
    private SqliteConnection _connection = null!;
    private FarmeOrtDbContext _context = null!;
    private UserRepository _repository = null!;

    [TestInitialize]
    public void SetUp()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(_connection).Options;
        _context = new FarmeOrtDbContext(options);
        _context.Database.EnsureCreated();
        _repository = new UserRepository(_context);
    }

    [TestCleanup]
    public void TearDown()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private static User CreateUser(string email = "bruno@mail.com", string nickname = "brunop")
    {
        var (user, _) = User.Create("Bruno", "Perez", email, nickname, "hashed-value",
            new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(user);
        return user;
    }

    [TestMethod]
    public async Task Should_PersistUser_When_UserIsAdded()
    {
        var user = CreateUser();

        await _repository.AddAsync(user);

        _context.ChangeTracker.Clear();
        var stored = await _context.Users.SingleAsync();
        Assert.AreEqual(user.Id, stored.Id);
        Assert.AreEqual("bruno@mail.com", stored.Email);
        Assert.AreEqual("hashed-value", stored.PasswordHash);
        Assert.AreEqual(new DateOnly(2005, 3, 15), stored.Birthday);
        Assert.AreEqual(Role.Player, stored.Role);
        Assert.AreEqual(1200, stored.Elo);
    }

    [TestMethod]
    public async Task Should_ReturnTrue_When_EmailIsAlreadyRegistered()
    {
        await _repository.AddAsync(CreateUser(email: "bruno@mail.com"));

        var exists = await _repository.ExistsByEmailAsync("bruno@mail.com");

        Assert.IsTrue(exists);
    }

    [TestMethod]
    public async Task Should_ReturnFalse_When_EmailIsNotRegistered()
    {
        await _repository.AddAsync(CreateUser(email: "bruno@mail.com"));

        var exists = await _repository.ExistsByEmailAsync("other@mail.com");

        Assert.IsFalse(exists);
    }

    [TestMethod]
    public async Task Should_ReturnTrue_When_NicknameIsAlreadyRegistered()
    {
        await _repository.AddAsync(CreateUser(nickname: "brunop"));

        var exists = await _repository.ExistsByNicknameAsync("brunop");

        Assert.IsTrue(exists);
    }

    [TestMethod]
    public async Task Should_ReturnFalse_When_NicknameIsNotRegistered()
    {
        await _repository.AddAsync(CreateUser(nickname: "brunop"));

        var exists = await _repository.ExistsByNicknameAsync("otherNick");

        Assert.IsFalse(exists);
    }

    [TestMethod]
    public async Task Should_ThrowDbUpdateException_When_EmailIsDuplicated()
    {
        await _repository.AddAsync(CreateUser(email: "bruno@mail.com", nickname: "brunop"));
        var duplicated = CreateUser(email: "bruno@mail.com", nickname: "otherNick");

        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => _repository.AddAsync(duplicated));
    }

    [TestMethod]
    public async Task Should_ThrowDbUpdateException_When_NicknameIsDuplicated()
    {
        await _repository.AddAsync(CreateUser(email: "bruno@mail.com", nickname: "brunop"));
        var duplicated = CreateUser(email: "other@mail.com", nickname: "brunop");

        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => _repository.AddAsync(duplicated));
    }

    [TestMethod]
    public async Task Should_ReturnUser_When_EmailIsRegistered()
    {
        await _repository.AddAsync(CreateUser(email: "bruno@mail.com"));
        _context.ChangeTracker.Clear();

        var found = await _repository.GetByEmailAsync("bruno@mail.com");

        Assert.IsNotNull(found);
        Assert.AreEqual("bruno@mail.com", found.Email);
    }

    [TestMethod]
    public async Task Should_ReturnNull_When_EmailIsNotRegistered()
    {
        var found = await _repository.GetByEmailAsync("missing@mail.com");

        Assert.IsNull(found);
    }

    [TestMethod]
    public async Task Should_ReturnUser_When_IdIsRegistered()
    {
        var user = CreateUser();
        await _repository.AddAsync(user);
        _context.ChangeTracker.Clear();

        var found = await _repository.GetByIdAsync(user.Id);

        Assert.IsNotNull(found);
        Assert.AreEqual(user.Id, found.Id);
    }

    [TestMethod]
    public async Task Should_ReturnNull_When_IdIsNotRegistered()
    {
        var found = await _repository.GetByIdAsync(Guid.NewGuid());

        Assert.IsNull(found);
    }
}
