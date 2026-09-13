using Domain.Entities;
using Domain.Enums;

namespace Domain.Tests;

[TestClass]
public class UserTests
{
    [TestMethod]
    public void Should_AssignProvidedValues_When_UserIsCreated()
    {
        var birthday = new DateOnly(2005, 3, 15);

        var user = new User("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", birthday, Role.Player);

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
        var user = new User("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);

        Assert.AreEqual(1200, user.Elo);
    }

    [TestMethod]
    public void Should_GenerateDifferentIds_When_TwoUsersAreCreated()
    {
        var user1 = new User("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        var user2 = new User("Ana", "Gomez", "ana@mail.com", "anag",
            "hashedPassword", new DateOnly(2000, 1, 1), Role.Player);

        Assert.AreNotEqual(user1.Id, user2.Id);
    }

    [TestMethod]
    public void Should_ThrowArgumentException_When_NameIsEmpty()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            new User(string.Empty, "Perez", "bruno@mail.com", "brunop",
                "hashedPassword", new DateOnly(2005, 3, 15), Role.Player));
    }

    [TestMethod]
    public void Should_ThrowArgumentException_When_SurnameIsShorterThanThreeCharacters()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            new User("Bruno", "Pe", "bruno@mail.com", "brunop",
                "hashedPassword", new DateOnly(2005, 3, 15), Role.Player));
    }

    [TestMethod]
    public void Should_ThrowArgumentException_When_SurnameIsLongerThanTwentyFiveCharacters()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            new User("Bruno", "PerezPerezPerezPerezPerezX", "bruno@mail.com", "brunop",
                "hashedPassword", new DateOnly(2005, 3, 15), Role.Player));
    }

    [TestMethod]
    public void Should_ThrowArgumentException_When_EmailFormatIsInvalid()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            new User("Bruno", "Perez", "bruno-mail.com", "brunop",
                "hashedPassword", new DateOnly(2005, 3, 15), Role.Player));
    }

    [TestMethod]
    public void Should_ThrowArgumentException_When_NicknameIsShorterThanThreeCharacters()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            new User("Bruno", "Perez", "bruno@mail.com", "ab",
                "hashedPassword", new DateOnly(2005, 3, 15), Role.Player));
    }

    [TestMethod]
    public void Should_ThrowArgumentException_When_NicknameIsLongerThanTwentyCharacters()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            new User("Bruno", "Perez", "bruno@mail.com", "bruno1234567890abcdef",
                "hashedPassword", new DateOnly(2005, 3, 15), Role.Player));
    }

    [TestMethod]
    public void Should_ThrowArgumentException_When_NicknameIsNotAlphanumeric()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            new User("Bruno", "Perez", "bruno@mail.com", "bruno perez",
                "hashedPassword", new DateOnly(2005, 3, 15), Role.Player));
    }

    [TestMethod]
    public void Should_ThrowArgumentException_When_PlayerIsYoungerThanThirteenYears()
    {
        var birthday = DateOnly.FromDateTime(DateTime.Now).AddYears(-10);

        Assert.ThrowsExactly<ArgumentException>(() =>
            new User("Bruno", "Perez", "bruno@mail.com", "brunop",
                "hashedPassword", birthday, Role.Player));
    }

    [TestMethod]
    public void Should_ThrowArgumentException_When_PlayerHasNotHadThirteenthBirthdayYetThisYear()
    {
        // Cumple 13 años recién dentro de unos días: hoy todavía tiene 12.
        var birthday = DateOnly.FromDateTime(DateTime.Now).AddYears(-13).AddDays(1);

        Assert.ThrowsExactly<ArgumentException>(() =>
            new User("Bruno", "Perez", "bruno@mail.com", "brunop",
                "hashedPassword", birthday, Role.Player));
    }

    [TestMethod]
    public void Should_CreateInstanceWithDefaultValues_When_PrivateConstructorIsInvokedByEfCore()
    {
        var user = (User)Activator.CreateInstance(typeof(User), nonPublic: true)!;

        Assert.AreEqual(Guid.Empty, user.Id);
        Assert.AreEqual(string.Empty, user.Name);
    }
}
