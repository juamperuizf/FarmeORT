using Domain.Entities;
using Domain.Enums;

namespace TestDomain;

[TestClass]
public class UserTests
{
    [TestMethod]
    public void Should_AssignProvidedValues_When_UserIsCreated()
    {
        var birthday = new DateOnly(2005, 3, 15);

        var (user, notification) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", birthday, Role.Player);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(user);
        Assert.AreEqual("Bruno", user.Name);
        Assert.AreEqual("Perez", user.Surname);
        Assert.AreEqual("bruno@mail.com", user.Email);
        Assert.AreEqual("brunop", user.Nickname);
        Assert.AreEqual("hashedPassword", user.PasswordHash);
        Assert.AreEqual(birthday, user.Birthday);
        Assert.AreEqual(Role.Player, user.Role);
    }

    [TestMethod]
    public void Should_SetInitialEloTo1200_When_UserIsCreated()
    {
        var (user, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNotNull(user);
        Assert.AreEqual(1200, user.Elo);
    }

    [TestMethod]
    public void Should_UpdateElo_When_BattleIsResolved()
    {
        var user = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player).User!;

        user.UpdateElo(1216);

        Assert.AreEqual(1216, user.Elo);
    }

    [TestMethod]
    public void Should_RejectEloBelowMinimum_When_BattleIsResolved()
    {
        var user = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player).User!;

        var notification = user.UpdateElo(99);

        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(1200, user.Elo);
    }

    [TestMethod]
    public void Should_GenerateDifferentIds_When_TwoUsersAreCreated()
    {
        var (user1, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        var (user2, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag",
            "hashedPassword", new DateOnly(2000, 1, 1), Role.Player);

        Assert.IsNotNull(user1);
        Assert.IsNotNull(user2);
        Assert.AreNotEqual(user1.Id, user2.Id);
    }

    [TestMethod]
    public void Should_ReturnNullUserAndError_When_NameIsEmpty()
    {
        var (user, notification) = User.Create(string.Empty, "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnOnlyEmptyError_When_SurnameIsEmpty()
    {
        var (user, notification) = User.Create("Bruno", string.Empty, "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNull(user);
        Assert.AreEqual(1, notification.Errors.Count);
        Assert.AreEqual("El apellido no puede ser nulo ni vacío.", notification.Errors[0].Message);
    }

    [TestMethod]
    public void Should_ReturnOnlyEmptyError_When_EmailIsEmpty()
    {
        var (user, notification) = User.Create("Bruno", "Perez", string.Empty, "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNull(user);
        Assert.AreEqual(1, notification.Errors.Count);
        Assert.AreEqual("El correo electrónico no puede ser nulo ni vacío.", notification.Errors[0].Message);
    }

    [TestMethod]
    public void Should_ReturnOnlyEmptyError_When_NicknameIsEmpty()
    {
        var (user, notification) = User.Create("Bruno", "Perez", "bruno@mail.com", string.Empty,
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNull(user);
        Assert.AreEqual(1, notification.Errors.Count);
        Assert.AreEqual("El nickname no puede ser nulo ni vacío.", notification.Errors[0].Message);
    }

    [TestMethod]
    public void Should_ReturnError_When_SurnameIsShorterThanThreeCharacters()
    {
        var (user, notification) = User.Create("Bruno", "Pe", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNull(user);
        Assert.AreEqual(1, notification.Errors.Count);
        Assert.AreEqual("El apellido debe tener entre 3 y 25 caracteres.", notification.Errors[0].Message);
    }

    [TestMethod]
    public void Should_ReturnError_When_SurnameIsLongerThanTwentyFiveCharacters()
    {
        var (user, notification) = User.Create("Bruno", "PerezPerezPerezPerezPerezX", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNull(user);
        Assert.AreEqual(1, notification.Errors.Count);
        Assert.AreEqual("El apellido debe tener entre 3 y 25 caracteres.", notification.Errors[0].Message);
    }

    [TestMethod]
    public void Should_ReturnError_When_EmailFormatIsInvalid()
    {
        var (user, notification) = User.Create("Bruno", "Perez", "bruno-mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_NicknameIsShorterThanThreeCharacters()
    {
        var (user, notification) = User.Create("Bruno", "Perez", "bruno@mail.com", "ab",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_NicknameIsLongerThanTwentyCharacters()
    {
        var (user, notification) = User.Create("Bruno", "Perez", "bruno@mail.com", "bruno1234567890abcdef",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_NicknameIsNotAlphanumeric()
    {
        var (user, notification) = User.Create("Bruno", "Perez", "bruno@mail.com", "bruno perez",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_PlayerIsYoungerThanThirteenYears()
    {
        var birthday = DateOnly.FromDateTime(DateTime.Now).AddYears(-10);

        var (user, notification) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", birthday, Role.Player);

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_PlayerHasNotHadThirteenthBirthdayYetThisYear()
    {
        var birthday = DateOnly.FromDateTime(DateTime.Now).AddYears(-13).AddDays(1);

        var (user, notification) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", birthday, Role.Player);

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_AccumulateAllErrors_When_MultipleFieldsAreInvalid()
    {
        var (user, notification) = User.Create(string.Empty, "Pe", "bruno-mail.com", "ab",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNull(user);
        Assert.AreEqual(4, notification.Errors.Count);
    }

    [TestMethod]
    public void Should_CreateInstanceWithDefaultValues_When_PrivateConstructorIsInvokedByEfCore()
    {
        var user = (User)Activator.CreateInstance(typeof(User), nonPublic: true)!;

        Assert.AreEqual(Guid.Empty, user.Id);
        Assert.AreEqual(string.Empty, user.Name);
    }

    [TestMethod]
    public void Should_ReturnOnlyEmptyError_When_BirthdayIsMissing()
    {
        var (user, notification) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", default, Role.Player);

        Assert.IsNull(user);
        Assert.AreEqual(1, notification.Errors.Count);
        Assert.AreEqual("La fecha de nacimiento no puede estar vacía.", notification.Errors[0].Message);
    }

    private static User CreateUser(Role role = Role.Player)
    {
        var (user, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop", "hashedPassword",
            new DateOnly(2005, 3, 15), role);
        Assert.IsNotNull(user);
        typeof(User).GetProperty(nameof(User.Elo))!.SetValue(user, 1450);
        return user;
    }

    [TestMethod]
    public void Should_UpdateFieldsAndKeepIdentityEloAndPassword_When_UpdateDataIsValid()
    {
        var user = CreateUser();
        var id = user.Id;

        var notification = user.Update("Ana", "Gomez", "ana@mail.com", "anag", new DateOnly(1990, 5, 20),
            Role.Organizer);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(id, user.Id);
        Assert.AreEqual("Ana", user.Name);
        Assert.AreEqual("Gomez", user.Surname);
        Assert.AreEqual("ana@mail.com", user.Email);
        Assert.AreEqual("anag", user.Nickname);
        Assert.AreEqual(new DateOnly(1990, 5, 20), user.Birthday);
        Assert.AreEqual(Role.Organizer, user.Role);
        Assert.AreEqual(1450, user.Elo);
        Assert.AreEqual("hashedPassword", user.PasswordHash);
    }

    [TestMethod]
    [DataRow("", "Gomez", "ana@mail.com", "anag", 1990)]
    [DataRow("Ana", "Go", "ana@mail.com", "anag", 1990)]
    [DataRow("Ana", "Gomez", "not-an-email", "anag", 1990)]
    [DataRow("Ana", "Gomez", "ana@mail.com", "an ag", 1990)]
    [DataRow("Ana", "Gomez", "ana@mail.com", "anag", 2025)]
    public void Should_RejectUpdateWithoutChangingUser_When_UpdateDataIsInvalid(string name, string surname,
        string email, string nickname, int birthYear)
    {
        var user = CreateUser();

        var notification = user.Update(name, surname, email, nickname, new DateOnly(birthYear, 1, 1), Role.Organizer);

        Assert.IsTrue(notification.HasErrors);
        Assert.IsTrue(notification.Errors.All(error => error.Kind == Domain.Shared.Validation.NotificationErrorKind.Validation));
        Assert.AreEqual("Bruno", user.Name);
        Assert.AreEqual("Perez", user.Surname);
        Assert.AreEqual("bruno@mail.com", user.Email);
        Assert.AreEqual("brunop", user.Nickname);
        Assert.AreEqual(new DateOnly(2005, 3, 15), user.Birthday);
        Assert.AreEqual(Role.Player, user.Role);
    }

    [TestMethod]
    public void Should_BeActiveByDefault_When_UserIsCreated()
    {
        var user = CreateUser();

        Assert.IsTrue(user.IsActive);
    }

    [TestMethod]
    public void Should_BecomeInactiveKeepingItsData_When_UserIsDeactivated()
    {
        var user = CreateUser(Role.Organizer);
        var id = user.Id;

        user.Deactivate();

        Assert.IsFalse(user.IsActive);
        Assert.AreEqual(id, user.Id);
        Assert.AreEqual("Bruno", user.Name);
        Assert.AreEqual("bruno@mail.com", user.Email);
        Assert.AreEqual("brunop", user.Nickname);
        Assert.AreEqual(Role.Organizer, user.Role);
        Assert.AreEqual(1450, user.Elo);
        Assert.AreEqual("hashedPassword", user.PasswordHash);
    }
}
