using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using DataAccess.Security;
using Domain.Enums;

namespace TestDataAccess;

[TestClass]
public class JwtTokenGeneratorTests
{
    private const string SigningKey = "test-signing-key-at-least-32-characters-long-for-hmac-sha256";
    private readonly JwtTokenGenerator _generator = new(SigningKey);

    [TestMethod]
    public void Should_IncludeUserIdAndRoleClaims_When_GeneratingToken()
    {
        var userId = Guid.NewGuid();

        var token = _generator.GenerateToken(userId, Role.Organizer);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.AreEqual(userId.ToString(), jwt.Claims.Single(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.AreEqual("Organizer", jwt.Claims.Single(c => c.Type == ClaimTypes.Role).Value);
    }

    [TestMethod]
    public void Should_SetExpirationToSixtyMinutesFromNow_When_GeneratingToken()
    {
        var before = DateTime.UtcNow;

        var token = _generator.GenerateToken(Guid.NewGuid(), Role.Player);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        var expectedExpiration = before.AddMinutes(60);
        Assert.IsLessThan(5, Math.Abs((jwt.ValidTo - expectedExpiration).TotalSeconds));
    }

    [TestMethod]
    public void Should_IncludeUniqueTokenId_When_GeneratingTokens()
    {
        var userId = Guid.NewGuid();

        var firstToken = _generator.GenerateToken(userId, Role.Player);
        var secondToken = _generator.GenerateToken(userId, Role.Player);

        var handler = new JwtSecurityTokenHandler();
        var firstId = handler.ReadJwtToken(firstToken).Id;
        var secondId = handler.ReadJwtToken(secondToken).Id;
        Assert.IsFalse(string.IsNullOrWhiteSpace(firstId));
        Assert.AreNotEqual(firstId, secondId);
    }
}
