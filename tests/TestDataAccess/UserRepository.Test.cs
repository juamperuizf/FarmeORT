using DataAccess;
using DataAccess.Repositories;
using Domain.Entities;
using Domain.Enums;
using IDataAccess;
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

    private static User CreateNamedUser(string name, string surname, string nickname, Role role = Role.Player)
    {
        var (user, _) = User.Create(name, surname, $"{nickname}@mail.com", nickname, "hashed-value",
            new DateOnly(2005, 3, 15), role);
        Assert.IsNotNull(user);
        return user;
    }

    [TestMethod]
    public void Should_PersistUser_When_UserIsAdded()
    {
        var user = CreateUser();

        _repository.Add(user);

        _context.ChangeTracker.Clear();
        var stored = _context.Users.Single();
        Assert.AreEqual(user.Id, stored.Id);
        Assert.AreEqual("bruno@mail.com", stored.Email);
        Assert.AreEqual("hashed-value", stored.PasswordHash);
        Assert.AreEqual(new DateOnly(2005, 3, 15), stored.Birthday);
        Assert.AreEqual(Role.Player, stored.Role);
        Assert.AreEqual(1200, stored.Elo);
    }

    [TestMethod]
    public void Should_ReturnTrue_When_EmailIsAlreadyRegistered()
    {
        _repository.Add(CreateUser(email: "bruno@mail.com"));

        var exists = _repository.ExistsByEmail("bruno@mail.com");

        Assert.IsTrue(exists);
    }

    [TestMethod]
    public void Should_ReturnFalse_When_EmailIsNotRegistered()
    {
        _repository.Add(CreateUser(email: "bruno@mail.com"));

        var exists = _repository.ExistsByEmail("other@mail.com");

        Assert.IsFalse(exists);
    }

    [TestMethod]
    public void Should_ReturnTrue_When_NicknameIsAlreadyRegistered()
    {
        _repository.Add(CreateUser(nickname: "brunop"));

        var exists = _repository.ExistsByNickname("brunop");

        Assert.IsTrue(exists);
    }

    [TestMethod]
    public void Should_ReturnFalse_When_NicknameIsNotRegistered()
    {
        _repository.Add(CreateUser(nickname: "brunop"));

        var exists = _repository.ExistsByNickname("otherNick");

        Assert.IsFalse(exists);
    }

    [TestMethod]
    public void Should_ThrowDbUpdateException_When_EmailIsDuplicated()
    {
        _repository.Add(CreateUser(email: "bruno@mail.com", nickname: "brunop"));
        var duplicated = CreateUser(email: "bruno@mail.com", nickname: "otherNick");

        Assert.ThrowsExactly<DbUpdateException>(() => _repository.Add(duplicated));
    }

    [TestMethod]
    public void Should_ThrowDbUpdateException_When_NicknameIsDuplicated()
    {
        _repository.Add(CreateUser(email: "bruno@mail.com", nickname: "brunop"));
        var duplicated = CreateUser(email: "other@mail.com", nickname: "brunop");

        Assert.ThrowsExactly<DbUpdateException>(() => _repository.Add(duplicated));
    }

    [TestMethod]
    public void Should_ReturnUser_When_EmailIsRegistered()
    {
        _repository.Add(CreateUser(email: "bruno@mail.com"));
        _context.ChangeTracker.Clear();

        var found = _repository.GetByEmail("bruno@mail.com");

        Assert.IsNotNull(found);
        Assert.AreEqual("bruno@mail.com", found.Email);
    }

    [TestMethod]
    public void Should_ReturnNull_When_EmailIsNotRegistered()
    {
        var found = _repository.GetByEmail("missing@mail.com");

        Assert.IsNull(found);
    }

    [TestMethod]
    public void Should_ReturnUser_When_IdIsRegistered()
    {
        var user = CreateUser();
        _repository.Add(user);
        _context.ChangeTracker.Clear();

        var found = _repository.GetById(user.Id);

        Assert.IsNotNull(found);
        Assert.AreEqual(user.Id, found.Id);
    }

    [TestMethod]
    public void Should_ReturnNull_When_IdIsNotRegistered()
    {
        var found = _repository.GetById(Guid.NewGuid());

        Assert.IsNull(found);
    }

    [TestMethod]
    public void Should_ReturnAllUsersOrderedByNickname_When_NoFiltersAreGiven()
    {
        _repository.Add(CreateNamedUser("Zoe", "Diaz", "zoe"));
        _repository.Add(CreateNamedUser("Ana", "Gomez", "ana"));
        _repository.Add(CreateNamedUser("Mia", "Lopez", "mia"));

        var users = _repository.GetAll(new UserFilter(null, null, null));

        CollectionAssert.AreEqual(new[] { "ana", "mia", "zoe" }, users.Select(user => user.Nickname).ToArray());
    }

    [TestMethod]
    public void Should_ReturnUsersWhoseNameContainsText_When_NameFilterIsGiven()
    {
        _repository.Add(CreateNamedUser("Ana", "Gomez", "anag"));
        _repository.Add(CreateNamedUser("Mariana", "Diaz", "mari"));
        _repository.Add(CreateNamedUser("Bruno", "Gomes", "brunog"));

        var users = _repository.GetAll(new UserFilter("ANA", null, null));

        CollectionAssert.AreEqual(new[] { "anag", "mari" }, users.Select(user => user.Nickname).ToArray());
    }

    [TestMethod]
    public void Should_ReturnUsersWhoseLastNameContainsText_When_LastNameFilterIsGiven()
    {
        _repository.Add(CreateNamedUser("Ana", "Gomez", "anag"));
        _repository.Add(CreateNamedUser("Mariana", "Diaz", "mari"));
        _repository.Add(CreateNamedUser("Bruno", "Gomes", "brunog"));

        var users = _repository.GetAll(new UserFilter(null, "gom", null));

        CollectionAssert.AreEqual(new[] { "anag", "brunog" }, users.Select(user => user.Nickname).ToArray());
    }

    [TestMethod]
    public void Should_ReturnUsersWhoseNicknameContainsText_When_NicknameFilterIsGiven()
    {
        _repository.Add(CreateNamedUser("Ana", "Gomez", "anag"));
        _repository.Add(CreateNamedUser("Mariana", "Diaz", "mari"));
        _repository.Add(CreateNamedUser("Bruno", "Gomes", "brunog"));

        var users = _repository.GetAll(new UserFilter(null, null, "RUN"));

        CollectionAssert.AreEqual(new[] { "brunog" }, users.Select(user => user.Nickname).ToArray());
    }

    [TestMethod]
    public void Should_CombineFiltersWithAnd_When_SeveralFiltersAreGiven()
    {
        _repository.Add(CreateNamedUser("Ana", "Gomez", "anag"));
        _repository.Add(CreateNamedUser("Mariana", "Diaz", "mari"));
        _repository.Add(CreateNamedUser("Bruno", "Gomes", "brunog"));

        var users = _repository.GetAll(new UserFilter("ana", "gom", null));

        CollectionAssert.AreEqual(new[] { "anag" }, users.Select(user => user.Nickname).ToArray());
    }

    [TestMethod]
    public void Should_ReturnOnlyUsersWithRole_When_RoleFilterIsGiven()
    {
        _repository.Add(CreateNamedUser("Ana", "Gomez", "anag", Role.Organizer));
        _repository.Add(CreateNamedUser("Mariana", "Diaz", "mari"));
        _repository.Add(CreateNamedUser("Bruno", "Gomes", "brunog", Role.Organizer));
        _repository.Add(CreateNamedUser("Carla", "Lopez", "carla", Role.Administrator));

        var users = _repository.GetAll(new UserFilter(null, null, null, Role.Organizer));

        CollectionAssert.AreEqual(new[] { "anag", "brunog" }, users.Select(user => user.Nickname).ToArray());
    }

    [TestMethod]
    public void Should_IgnoreBlankFilters_When_FiltersAreWhitespace()
    {
        _repository.Add(CreateNamedUser("Ana", "Gomez", "anag"));
        _repository.Add(CreateNamedUser("Bruno", "Gomes", "brunog"));

        var users = _repository.GetAll(new UserFilter(" ", string.Empty, "  "));

        Assert.HasCount(2, users);
    }

    [TestMethod]
    public void Should_PersistChanges_When_UserIsUpdated()
    {
        var user = CreateNamedUser("Ana", "Gomez", "anag");
        _repository.Add(user);
        var stored = _repository.GetById(user.Id)!;

        var notification = stored.Update("Mariana", "Diaz", "mari@mail.com", "mari", new DateOnly(1991, 2, 3),
            Role.Organizer);
        _repository.Update(stored);
        _context.ChangeTracker.Clear();

        Assert.IsFalse(notification.HasErrors);
        var reloaded = _context.Users.Single();
        Assert.AreEqual(user.Id, reloaded.Id);
        Assert.AreEqual("Mariana", reloaded.Name);
        Assert.AreEqual("Diaz", reloaded.Surname);
        Assert.AreEqual("mari@mail.com", reloaded.Email);
        Assert.AreEqual("mari", reloaded.Nickname);
        Assert.AreEqual(new DateOnly(1991, 2, 3), reloaded.Birthday);
        Assert.AreEqual(Role.Organizer, reloaded.Role);
        Assert.AreEqual(1200, reloaded.Elo);
        Assert.AreEqual("hashed-value", reloaded.PasswordHash);
    }

    [TestMethod]
    public void Should_IgnoreExcludedUser_When_CheckingEmailAndNicknameUniqueness()
    {
        var ana = CreateNamedUser("Ana", "Gomez", "anag");
        var bruno = CreateNamedUser("Bruno", "Perez", "brunop");
        _repository.Add(ana);
        _repository.Add(bruno);

        Assert.IsFalse(_repository.ExistsByEmail("anag@mail.com", ana.Id));
        Assert.IsTrue(_repository.ExistsByEmail("anag@mail.com", bruno.Id));
        Assert.IsFalse(_repository.ExistsByEmail("other@mail.com", bruno.Id));
        Assert.IsFalse(_repository.ExistsByNickname("anag", ana.Id));
        Assert.IsTrue(_repository.ExistsByNickname("anag", bruno.Id));
        Assert.IsFalse(_repository.ExistsByNickname("other", bruno.Id));
    }

    [TestMethod]
    public void Should_PersistInactiveState_When_UserIsDeactivated()
    {
        var user = CreateNamedUser("Ana", "Gomez", "anag");
        _repository.Add(user);
        var stored = _context.Users.Single();

        stored.Deactivate();
        _repository.Update(stored);
        _context.ChangeTracker.Clear();

        var reloaded = _context.Users.Single();
        Assert.AreEqual(user.Id, reloaded.Id);
        Assert.IsFalse(reloaded.IsActive);
        Assert.AreEqual("anag", reloaded.Nickname);
        Assert.AreEqual("anag@mail.com", reloaded.Email);
    }

    [TestMethod]
    public void Should_KeepEmailAndNicknameReserved_When_UserIsInactive()
    {
        var user = CreateNamedUser("Ana", "Gomez", "anag");
        user.Deactivate();
        _repository.Add(user);

        Assert.IsTrue(_repository.ExistsByEmail("anag@mail.com"));
        Assert.IsTrue(_repository.ExistsByNickname("anag"));
        Assert.IsTrue(_repository.ExistsByEmail("anag@mail.com", Guid.NewGuid()));
        Assert.IsTrue(_repository.ExistsByNickname("anag", Guid.NewGuid()));
        Assert.ThrowsExactly<DbUpdateException>(() => _repository.Add(CreateNamedUser("Otra", "Persona", "anag")));
    }

    [TestMethod]
    public void Should_ReturnNull_When_UserIsInactive()
    {
        var user = CreateNamedUser("Ana", "Gomez", "anag");
        user.Deactivate();
        _repository.Add(user);
        _context.ChangeTracker.Clear();

        Assert.IsNull(_repository.GetById(user.Id));
        Assert.IsNull(_repository.GetByEmail("anag@mail.com"));
    }

    [TestMethod]
    public void Should_ExcludeInactiveUsers_When_UsersAreListed()
    {
        var active = CreateNamedUser("Ana", "Gomez", "anag");
        var inactive = CreateNamedUser("Bruno", "Perez", "brunop");
        inactive.Deactivate();
        _repository.Add(active);
        _repository.Add(inactive);

        var users = _repository.GetAll(new UserFilter(null, null, null));
        var filtered = _repository.GetAll(new UserFilter("Bruno", null, null));

        CollectionAssert.AreEqual(new[] { "anag" }, users.Select(user => user.Nickname).ToArray());
        Assert.IsEmpty(filtered);
    }
}
