using BusinessLogic;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IDataAccess;
using Models;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class UserServiceTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();

    private static RegisterUserRequest ValidRequest()
    {
        return new RegisterUserRequest("Bruno", "Perez", "bruno@mail.com", "brunop",
            "StrongPassword#123", new DateOnly(2005, 3, 15));
    }

    private static RegisterUserRequest RequestWithPassword(string password)
    {
        return new RegisterUserRequest("Bruno", "Perez", "bruno@mail.com", "brunop",
            password, new DateOnly(2005, 3, 15));
    }

    private UserService CreateService()
    {
        return new UserService(_userRepository.Object, _passwordHasher.Object);
    }

    [TestMethod]
    public async Task Should_RegisterPlayerWithHashedPasswordAndInitialElo_When_DataIsValid()
    {
        _passwordHasher.Setup(h => h.Hash("StrongPassword#123")).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = await service.RegisterUser(ValidRequest());

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(user);
        Assert.AreEqual(Role.Player, user.Role);
        Assert.AreEqual(1200, user.Elo);
        Assert.AreEqual("hashed-value", user.PasswordHash);
        _userRepository.Verify(r => r.AddAsync(user), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnErrorsWithoutThrowing_When_EmailFormatIsInvalid()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();
        var request = new RegisterUserRequest("Bruno", "Perez", "bruno-mail.com", "brunop",
            "StrongPassword#123", new DateOnly(2005, 3, 15));

        var (user, notification) = await service.RegisterUser(request);

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
        _userRepository.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnErrorAndNotSave_When_EmailIsAlreadyRegistered()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        _userRepository.Setup(r => r.ExistsByEmailAsync("bruno@mail.com")).ReturnsAsync(true);
        var service = CreateService();

        var (user, notification) = await service.RegisterUser(ValidRequest());

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        _userRepository.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnErrorAndNotSave_When_NicknameIsAlreadyRegistered()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        _userRepository.Setup(r => r.ExistsByNicknameAsync("brunop")).ReturnsAsync(true);
        var service = CreateService();

        var (user, notification) = await service.RegisterUser(ValidRequest());

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        _userRepository.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnError_When_PasswordIsShorterThanFifteenCharacters()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = await service.RegisterUser(RequestWithPassword("Short1#"));

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public async Task Should_ReturnError_When_PasswordIsLongerThanTwentyFiveCharacters()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = await service.RegisterUser(RequestWithPassword("StrongPassword#12345678900"));

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public async Task Should_ReturnError_When_PasswordHasNoUppercase()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = await service.RegisterUser(RequestWithPassword("weakpassword#123"));

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public async Task Should_ReturnError_When_PasswordHasNoLowercase()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = await service.RegisterUser(RequestWithPassword("WEAKPASSWORD#123"));

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public async Task Should_ReturnError_When_PasswordHasNoNumber()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = await service.RegisterUser(RequestWithPassword("WeakPassword#Only"));

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public async Task Should_ReturnError_When_PasswordHasNoSymbol()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = await service.RegisterUser(RequestWithPassword("WeakPassword1234"));

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public async Task Should_ReturnError_When_PasswordIsNull()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-value");
        var service = CreateService();

        var (user, notification) = await service.RegisterUser(RequestWithPassword(null!));

        Assert.IsNull(user);
        Assert.HasCount(1, notification.Errors);
        Assert.AreEqual("Password can't be null or empty.", notification.Errors[0].Message);
        _userRepository.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_NotHashPassword_When_PasswordIsMissing()
    {
        var service = CreateService();

        await service.RegisterUser(RequestWithPassword(null!));

        _passwordHasher.Verify(h => h.Hash(It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnErrorsWithoutThrowing_When_AllFieldsAreMissing()
    {
        var service = CreateService();
        var request = new RegisterUserRequest(null!, null!, null!, null!, null!, default);

        var (user, notification) = await service.RegisterUser(request);

        Assert.IsNull(user);
        Assert.IsTrue(notification.HasErrors);
        _userRepository.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Never);
    }
}
