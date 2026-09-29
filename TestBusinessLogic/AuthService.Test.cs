using BusinessLogic;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IDataAccess;
using Models;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly Mock<ITokenGenerator> _tokenGenerator = new();

    private AuthService CreateService()
    {
        return new AuthService(_userRepository.Object, _passwordHasher.Object, _tokenGenerator.Object);
    }

    [TestMethod]
    public async Task Should_ReturnTokenAndUserData_When_CredentialsAreValid()
    {
        var (user, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashed-value", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(user);
        _userRepository.Setup(r => r.GetByEmailAsync("bruno@mail.com")).ReturnsAsync(user);
        _passwordHasher.Setup(h => h.Verify("StrongPassword#123", "hashed-value")).Returns(true);
        _tokenGenerator.Setup(t => t.GenerateToken(user.Id, Role.Player)).Returns("token-value");
        var service = CreateService();
        var request = new LoginRequest("bruno@mail.com", "StrongPassword#123");

        var (response, notification) = await service.Login(request);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(response);
        Assert.AreEqual("token-value", response.Token);
        Assert.AreEqual(user.Id, response.UserId);
        Assert.AreEqual("Player", response.Role);
    }

    [TestMethod]
    public async Task Should_ReportAuthenticationFailure_When_EmailDoesNotExist()
    {
        _userRepository.Setup(r => r.GetByEmailAsync("missing@mail.com")).ReturnsAsync((User?)null);
        var service = CreateService();
        var request = new LoginRequest("missing@mail.com", "StrongPassword#123");

        var (response, notification) = await service.Login(request);

        Assert.IsNull(response);
        Assert.HasCount(1, notification.Errors);
        Assert.AreEqual(NotificationErrorKind.AuthenticationFailed, notification.Errors[0].Kind);
        _tokenGenerator.Verify(t => t.GenerateToken(It.IsAny<Guid>(), It.IsAny<Role>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReportAuthenticationFailure_When_PasswordIsIncorrect()
    {
        var (user, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashed-value", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(user);
        _userRepository.Setup(r => r.GetByEmailAsync("bruno@mail.com")).ReturnsAsync(user);
        _passwordHasher.Setup(h => h.Verify("WrongPassword#123", "hashed-value")).Returns(false);
        var service = CreateService();
        var request = new LoginRequest("bruno@mail.com", "WrongPassword#123");

        var (response, notification) = await service.Login(request);

        Assert.IsNull(response);
        Assert.HasCount(1, notification.Errors);
        Assert.AreEqual(NotificationErrorKind.AuthenticationFailed, notification.Errors[0].Kind);
        _tokenGenerator.Verify(t => t.GenerateToken(It.IsAny<Guid>(), It.IsAny<Role>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnError_When_EmailIsEmpty()
    {
        var service = CreateService();
        var request = new LoginRequest(string.Empty, "StrongPassword#123");

        var (response, notification) = await service.Login(request);

        Assert.IsNull(response);
        Assert.IsTrue(notification.HasErrors);
        _userRepository.Verify(r => r.GetByEmailAsync(It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnError_When_PasswordIsEmpty()
    {
        var service = CreateService();
        var request = new LoginRequest("bruno@mail.com", string.Empty);

        var (response, notification) = await service.Login(request);

        Assert.IsNull(response);
        Assert.IsTrue(notification.HasErrors);
        _userRepository.Verify(r => r.GetByEmailAsync(It.IsAny<string>()), Times.Never);
    }
}
