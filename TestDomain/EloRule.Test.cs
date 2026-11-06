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

    [TestMethod]
    public void Should_StoreTrimmedName_When_NameHasSurroundingSpaces()
    {
        var (rule, notification) = EloRule.Create("  Intensiva  ", 48);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(rule);
        Assert.AreEqual("Intensiva", rule.Name);
    }

    [TestMethod]
    public void Should_ReturnNameError_When_TrimmedNameIsTooShort()
    {
        var (rule, notification) = EloRule.Create(" ab ", 48);

        Assert.IsNull(rule);
        CollectionAssert.AreEqual(new[] { "Name needs to be between 3 and 30 characters." },
            notification.Errors.Select(error => error.Message).ToArray());
    }

    [TestMethod]
    [DataRow("abc", 0)]
    [DataRow("123456789012345678901234567890", 64)]
    public void Should_CreateRule_When_ValuesAreOnTheBoundaries(string name, int kFactor)
    {
        var (rule, notification) = EloRule.Create(name, kFactor);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(rule);
        Assert.AreEqual(name, rule.Name);
        Assert.AreEqual(kFactor, rule.KFactor);
    }
}
