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
    public void Should_ReturnTokenAndUserData_When_CredentialsAreValid()
    {
        var (user, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashed-value", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(user);
        _userRepository.Setup(r => r.GetByEmail("bruno@mail.com")).Returns(user);
        _passwordHasher.Setup(h => h.Verify("StrongPassword#123", "hashed-value")).Returns(true);
        _tokenGenerator.Setup(t => t.GenerateToken(user.Id, Role.Player)).Returns("token-value");
        var service = CreateService();
        var request = new LoginRequest("bruno@mail.com", "StrongPassword#123");

        var (response, notification) = service.Login(request);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(response);
        Assert.AreEqual("token-value", response.Token);
        Assert.AreEqual(user.Id, response.UserId);
        Assert.AreEqual("Player", response.Role);
    }

    [TestMethod]
    public void Should_RejectToken_When_UserIsInactive()
    {
        var (user, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashed-value", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(user);
        user.Deactivate();
        _userRepository.Setup(repository => repository.GetById(user.Id)).Returns(user);
        var service = CreateService();

        var isCurrentUser = service.IsCurrentUser(user.Id, Role.Player);

        Assert.IsFalse(isCurrentUser);
    }

    [TestMethod]
    public void Should_ReportAuthenticationFailure_When_EmailDoesNotExist()
    {
        _userRepository.Setup(r => r.GetByEmail("missing@mail.com")).Returns((User?)null);
        var service = CreateService();
        var request = new LoginRequest("missing@mail.com", "StrongPassword#123");

        var (response, notification) = service.Login(request);

        Assert.IsNull(response);
        Assert.HasCount(1, notification.Errors);
        Assert.AreEqual(NotificationErrorKind.AuthenticationFailed, notification.Errors[0].Kind);
        _tokenGenerator.Verify(t => t.GenerateToken(It.IsAny<Guid>(), It.IsAny<Role>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReportAuthenticationFailure_When_PasswordIsIncorrect()
    {
        var (user, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashed-value", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(user);
        _userRepository.Setup(r => r.GetByEmail("bruno@mail.com")).Returns(user);
        _passwordHasher.Setup(h => h.Verify("WrongPassword#123", "hashed-value")).Returns(false);
        var service = CreateService();
        var request = new LoginRequest("bruno@mail.com", "WrongPassword#123");

        var (response, notification) = service.Login(request);

        Assert.IsNull(response);
        Assert.HasCount(1, notification.Errors);
        Assert.AreEqual(NotificationErrorKind.AuthenticationFailed, notification.Errors[0].Kind);
        _tokenGenerator.Verify(t => t.GenerateToken(It.IsAny<Guid>(), It.IsAny<Role>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnError_When_EmailIsEmpty()
    {
        var service = CreateService();
        var request = new LoginRequest(string.Empty, "StrongPassword#123");

        var (response, notification) = service.Login(request);

        Assert.IsNull(response);
        Assert.IsTrue(notification.HasErrors);
        _userRepository.Verify(r => r.GetByEmail(It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnError_When_PasswordIsEmpty()
    {
        var service = CreateService();
        var request = new LoginRequest("bruno@mail.com", string.Empty);

        var (response, notification) = service.Login(request);

        Assert.IsNull(response);
        Assert.IsTrue(notification.HasErrors);
        _userRepository.Verify(r => r.GetByEmail(It.IsAny<string>()), Times.Never);
    }
}
