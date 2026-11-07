using BusinessLogic;
using IBusinessLogic;
using ImporterContract;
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
}
