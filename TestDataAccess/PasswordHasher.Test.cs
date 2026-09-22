using DataAccess.Security;

namespace TestDataAccess;

[TestClass]
public class PasswordHasherTests
{
    private const string Password = "StrongPassword#123";
    private readonly PasswordHasher _hasher = new();

    [TestMethod]
    public void Should_NotContainPlainPassword_When_HashingPassword()
    {
        var hash = _hasher.Hash(Password);

        Assert.DoesNotContain(Password, hash);
    }

    [TestMethod]
    public void Should_ReturnDifferentHashes_When_HashingSamePasswordTwice()
    {
        var firstHash = _hasher.Hash(Password);
        var secondHash = _hasher.Hash(Password);

        Assert.AreNotEqual(firstHash, secondHash);
    }
}
