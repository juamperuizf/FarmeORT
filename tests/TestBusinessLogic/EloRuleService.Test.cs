using BusinessLogic;
using Domain.Entities;
using Domain.Shared.Validation;
using IDataAccess;
using Models;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class EloRuleServiceTests
{
    private readonly Mock<IEloRuleRepository> _eloRuleRepository = new(MockBehavior.Strict);

    private EloRuleService CreateService()
    {
        return new EloRuleService(_eloRuleRepository.Object);
    }

    private static EloRule CreateRule(string name = "Intensiva", int kFactor = 48)
    {
        var (rule, _) = EloRule.Create(name, kFactor);
        Assert.IsNotNull(rule);
        return rule;
    }

    [TestMethod]
    public void Should_AddRuleAndReturnIt_When_DataIsValidAndNameIsFree()
    {
        _eloRuleRepository.Setup(r => r.ExistsByName("Intensiva")).Returns(false);
        _eloRuleRepository.Setup(r => r.Add(It.Is<EloRule>(rule => rule.Name == "Intensiva" && rule.KFactor == 48)));
        var service = CreateService();

        var (rule, notification) = service.CreateEloRule(new CreateEloRuleRequest("Intensiva", 48));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(rule);
        Assert.AreEqual("Intensiva", rule.Name);
        Assert.AreEqual(48, rule.KFactor);
        _eloRuleRepository.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnRepositoryRules_When_GettingEloRules()
    {
        var rules = new List<EloRule> { CreateRule("Estandar", 32), CreateRule() };
        _eloRuleRepository.Setup(r => r.GetAll()).Returns(rules);
        var service = CreateService();

        var result = service.GetEloRules();

        CollectionAssert.AreEqual(rules, result.ToList());
        _eloRuleRepository.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnRepositoryRule_When_GettingEloRuleById()
    {
        var rule = CreateRule();
        _eloRuleRepository.Setup(r => r.GetById(rule.Id)).Returns(rule);
        var service = CreateService();

        var (result, notification) = service.GetEloRule(rule.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreSame(rule, result);
        _eloRuleRepository.VerifyAll();
    }

    [TestMethod]
    public void Should_UpdateRuleAndPersist_When_DataIsValidAndNameIsFree()
    {
        var rule = CreateRule();
        _eloRuleRepository.Setup(r => r.GetById(rule.Id)).Returns(rule);
        _eloRuleRepository.Setup(r => r.ExistsByNameExcluding("Torneo largo", rule.Id)).Returns(false);
        _eloRuleRepository.Setup(r => r.Update(rule));
        var service = CreateService();

        var (result, notification) = service.UpdateEloRule(rule.Id, new UpdateEloRuleRequest("Torneo largo", 16));

        Assert.IsFalse(notification.HasErrors);
        Assert.AreSame(rule, result);
        Assert.AreEqual("Torneo largo", rule.Name);
        Assert.AreEqual(16, rule.KFactor);
        _eloRuleRepository.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnConflictAndNotSave_When_NameIsAlreadyRegisteredOnCreate()
    {
        _eloRuleRepository.Setup(r => r.ExistsByName("Intensiva")).Returns(true);
        var service = CreateService();

        var (rule, notification) = service.CreateEloRule(new CreateEloRuleRequest("Intensiva", 48));

        Assert.IsNull(rule);
        CollectionAssert.AreEqual(new[] { "El nombre ya está registrado." },
            notification.Errors.Select(error => error.Message).ToArray());
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        _eloRuleRepository.Verify(r => r.Add(It.IsAny<EloRule>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_GettingEloRuleThatDoesNotExist()
    {
        var id = Guid.NewGuid();
        _eloRuleRepository.Setup(r => r.GetById(id)).Returns((EloRule?)null);
        var service = CreateService();

        var (rule, notification) = service.GetEloRule(id);

        Assert.IsNull(rule);
        CollectionAssert.AreEqual(new[] { "No se encontró la regla de ELO." },
            notification.Errors.Select(error => error.Message).ToArray());
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_RuleToUpdateDoesNotExist()
    {
        var id = Guid.NewGuid();
        _eloRuleRepository.Setup(r => r.GetById(id)).Returns((EloRule?)null);
        var service = CreateService();

        var (rule, notification) = service.UpdateEloRule(id, new UpdateEloRuleRequest("Intensiva", 48));

        Assert.IsNull(rule);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
        _eloRuleRepository.Verify(r => r.Update(It.IsAny<EloRule>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnConflictAndKeepValues_When_AnotherRuleUsesTheNameOnUpdate()
    {
        var rule = CreateRule();
        _eloRuleRepository.Setup(r => r.GetById(rule.Id)).Returns(rule);
        _eloRuleRepository.Setup(r => r.ExistsByNameExcluding("Estandar", rule.Id)).Returns(true);
        var service = CreateService();

        var (result, notification) = service.UpdateEloRule(rule.Id, new UpdateEloRuleRequest(" Estandar ", 16));

        Assert.IsNull(result);
        CollectionAssert.AreEqual(new[] { "El nombre ya está registrado." },
            notification.Errors.Select(error => error.Message).ToArray());
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        Assert.AreEqual("Intensiva", rule.Name);
        Assert.AreEqual(48, rule.KFactor);
        _eloRuleRepository.Verify(r => r.Update(It.IsAny<EloRule>()), Times.Never);
    }
}
