using BusinessLogic;
using Domain.Shared.Validation;
using IBusinessLogic;
using ImporterContract;
using Models;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class SkillImportServiceTests
{
    private readonly Mock<IImporterCatalog> _importerCatalog = new(MockBehavior.Strict);
    private readonly Mock<ISkillService> _skillService = new(MockBehavior.Strict);

    private SkillImportService CreateService()
    {
        return new SkillImportService(_importerCatalog.Object, _skillService.Object);
    }

    [TestMethod]
    public void Should_ReturnImportersWithTheirParameters_When_GettingImporters()
    {
        var importer = new DummyImporter("json", [new ImporterParameter("path", "JSON file path",
            ParameterType.FilePath, true)]);
        _importerCatalog.Setup(c => c.GetImporters()).Returns([importer]);
        var service = CreateService();

        var result = service.GetImporters();

        Assert.HasCount(1, result);
        Assert.AreEqual("json", result[0].Name);
        Assert.HasCount(1, result[0].Parameters);
        Assert.AreEqual("path", result[0].Parameters[0].Name);
        Assert.AreEqual("JSON file path", result[0].Parameters[0].Label);
        Assert.AreEqual("FilePath", result[0].Parameters[0].Type);
        Assert.IsTrue(result[0].Parameters[0].IsRequired);
        _importerCatalog.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnNotFoundAndNotCreateSkills_When_ImporterDoesNotExist()
    {
        var importer = new DummyImporter("json", []);
        _importerCatalog.Setup(c => c.GetImporters()).Returns([importer]);
        var service = CreateService();

        var (response, notification) = service.Import("csv", new ImportSkillsRequest(new Dictionary<string, string>()));

        Assert.IsNull(response);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
        Assert.AreEqual("Importer was not found.", notification.Errors[0].Message);
        _importerCatalog.VerifyAll();
        _skillService.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public void Should_ReturnValidationErrorAndNotReadTheSource_When_RequiredParameterIsMissing(string? pathValue)
    {
        var wasRead = false;
        var importer = new DummyImporter("json", [new ImporterParameter("path", "JSON file path",
            ParameterType.FilePath, true)], _ =>
        {
            wasRead = true;
            return new ImportReadResult([], []);
        });
        _importerCatalog.Setup(c => c.GetImporters()).Returns([importer]);
        var service = CreateService();
        var values = pathValue is null ? null : new Dictionary<string, string> { ["path"] = pathValue };

        var (response, notification) = service.Import("json", new ImportSkillsRequest(values));

        Assert.IsNull(response);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors[0].Kind);
        Assert.AreEqual("Parameter 'path' is required.", notification.Errors[0].Message);
        Assert.IsFalse(wasRead);
        _skillService.VerifyNoOtherCalls();
    }
}
