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
        Assert.AreEqual("Surname can't be null or empty.", notification.Errors[0].Message);
    }

    [TestMethod]
    public void Should_ReturnOnlyEmptyError_When_EmailIsEmpty()
    {
        var (user, notification) = User.Create("Bruno", "Perez", string.Empty, "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNull(user);
        Assert.AreEqual(1, notification.Errors.Count);
        Assert.AreEqual("Email can't be null or empty.", notification.Errors[0].Message);
    }

    [TestMethod]
    public void Should_ReturnOnlyEmptyError_When_NicknameIsEmpty()
    {
        var (user, notification) = User.Create("Bruno", "Perez", "bruno@mail.com", string.Empty,
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNull(user);
        Assert.AreEqual(1, notification.Errors.Count);
        Assert.AreEqual("Nickname can't be null or empty.", notification.Errors[0].Message);
    }

    [TestMethod]
    public void Should_ReturnError_When_SurnameIsShorterThanThreeCharacters()
    {
        var (user, notification) = User.Create("Bruno", "Pe", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_SurnameIsLongerThanTwentyFiveCharacters()
    {
        var (user, notification) = User.Create("Bruno", "PerezPerezPerezPerezPerezX", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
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
        Assert.AreEqual("Birthday can't be empty.", notification.Errors[0].Message);
    }
}
