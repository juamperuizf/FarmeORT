using BusinessLogic;
using Domain.Entities;
using Domain.Enums;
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
        Assert.AreEqual(Role.Player, response.Role);
    }
}
