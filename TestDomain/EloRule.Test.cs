using Domain.Entities;

namespace TestDomain;

[TestClass]
public class EloRuleTests
{
    [TestMethod]
    [DataRow("", "Name can't be null or empty.")]
    [DataRow("   ", "Name can't be null or empty.")]
    [DataRow("ab", "Name needs to be between 3 and 30 characters.")]
    [DataRow("1234567890123456789012345678901", "Name needs to be between 3 and 30 characters.")]
    public void Should_ReturnNameError_When_NameIsInvalid(string name, string expectedMessage)
    {
        var (rule, notification) = EloRule.Create(name, 32);

        Assert.IsNull(rule);
        CollectionAssert.AreEqual(new[] { expectedMessage },
            notification.Errors.Select(error => error.Message).ToArray());
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(65)]
    public void Should_ReturnKFactorError_When_KFactorIsOutOfRange(int kFactor)
    {
        var (rule, notification) = EloRule.Create("Intensiva", kFactor);

        Assert.IsNull(rule);
        CollectionAssert.AreEqual(new[] { "K factor needs to be between 0 and 64." },
            notification.Errors.Select(error => error.Message).ToArray());
    }
}
