using BusinessLogic;
using Domain.Entities;
using Domain.Enums;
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
}
