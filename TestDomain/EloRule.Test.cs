using Domain.Entities;

namespace TestDomain;

[TestClass]
public class EloRuleTests
{
    [TestMethod]
    [DataRow("", "El nombre no puede ser nulo ni vacío.")]
    [DataRow("   ", "El nombre no puede ser nulo ni vacío.")]
    [DataRow("ab", "El nombre debe tener entre 3 y 30 caracteres.")]
    [DataRow("1234567890123456789012345678901", "El nombre debe tener entre 3 y 30 caracteres.")]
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
        CollectionAssert.AreEqual(new[] { "El factor K debe estar entre 0 y 64." },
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
        CollectionAssert.AreEqual(new[] { "El nombre debe tener entre 3 y 30 caracteres." },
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

    [TestMethod]
    public void Should_ChangeNameAndKFactor_When_UpdateIsValid()
    {
        var (rule, _) = EloRule.Create("Intensiva", 48);
        Assert.IsNotNull(rule);

        var notification = rule.Update("  Torneo largo ", 16);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual("Torneo largo", rule.Name);
        Assert.AreEqual(16, rule.KFactor);
    }

    [TestMethod]
    public void Should_KeepPreviousValues_When_UpdateIsInvalid()
    {
        var (rule, _) = EloRule.Create("Intensiva", 48);
        Assert.IsNotNull(rule);

        var notification = rule.Update("ab", 65);

        CollectionAssert.AreEqual(
            new[] { "El nombre debe tener entre 3 y 30 caracteres.", "El factor K debe estar entre 0 y 64." },
            notification.Errors.Select(error => error.Message).ToArray());
        Assert.AreEqual("Intensiva", rule.Name);
        Assert.AreEqual(48, rule.KFactor);
    }

    [TestMethod]
    public void Should_CreateInstanceWithDefaultValues_When_PrivateConstructorIsInvokedByEfCore()
    {
        var rule = (EloRule)Activator.CreateInstance(typeof(EloRule), nonPublic: true)!;

        Assert.AreEqual(Guid.Empty, rule.Id);
        Assert.AreEqual(string.Empty, rule.Name);
        Assert.AreEqual(0, rule.KFactor);
    }
}
