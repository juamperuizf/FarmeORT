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

    [TestMethod]
    public void Should_ReturnTrue_When_PasswordMatchesHash()
    {
        var hash = _hasher.Hash(Password);

        var isValid = _hasher.Verify(Password, hash);

        Assert.IsTrue(isValid);
    }

    [TestMethod]
    public void Should_ReturnFalse_When_PasswordDoesNotMatchHash()
    {
        var hash = _hasher.Hash(Password);

        var isValid = _hasher.Verify("WrongPassword#123", hash);

        Assert.IsFalse(isValid);
    }

    [TestMethod]
    public void Should_ReturnFalse_When_StoredHashHasInvalidFormat()
    {
        var isValid = _hasher.Verify(Password, "not-a-valid-hash");

        Assert.IsFalse(isValid);
    }
}
