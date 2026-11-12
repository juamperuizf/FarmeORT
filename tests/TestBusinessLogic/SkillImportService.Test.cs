using BusinessLogic;
using Domain.Entities;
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

        var (response, notification) = service.Import(Guid.NewGuid(), "csv", new ImportSkillsRequest(new Dictionary<string, string>()));

        Assert.IsNull(response);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
        Assert.AreEqual("No se encontró el importador.", notification.Errors[0].Message);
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

        var (response, notification) = service.Import(Guid.NewGuid(), "json", new ImportSkillsRequest(values));

        Assert.IsNull(response);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors[0].Kind);
        Assert.AreEqual("El parámetro 'path' es obligatorio.", notification.Errors[0].Message);
        Assert.IsFalse(wasRead);
        _skillService.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Should_CreateEverySkillAndReportThem_When_AllRecordsAreValid()
    {
        IReadOnlyDictionary<string, string>? receivedValues = null;
        var importer = new DummyImporter("json", [new ImporterParameter("path", "JSON file path",
            ParameterType.FilePath, true)], values =>
        {
            receivedValues = values;
            return new ImportReadResult([
                new ImportedSkill(1, "FIRE1", "Fire blast", "Throws a ball of fire at the rival.", "Fire", 3),
                new ImportedSkill(2, "ICE01", "Ice wall", "Raises a wall of ice in front of you.", "Ice", 2),
            ], []);
        });
        _importerCatalog.Setup(c => c.GetImporters()).Returns([importer]);
        _skillService.Setup(s => s.CreateImportedSkill(It.IsAny<Guid>(), It.Is<CreateSkillRequest>(r => r.Code == "FIRE1"
                && r.Name == "Fire blast" && r.Description == "Throws a ball of fire at the rival."
                && r.Category == "Fire" && r.Difficulty == 3), It.IsAny<string>()))
            .Returns((CreateSkill("FIRE1"), new Notification()));
        _skillService.Setup(s => s.CreateImportedSkill(It.IsAny<Guid>(), It.Is<CreateSkillRequest>(r => r.Code == "ICE01"
                && r.Name == "Ice wall" && r.Description == "Raises a wall of ice in front of you."
                && r.Category == "Ice" && r.Difficulty == 2), It.IsAny<string>()))
            .Returns((CreateSkill("ICE01"), new Notification()));
        var service = CreateService();

        var (response, notification) = service.Import(Guid.NewGuid(), "json",
            new ImportSkillsRequest(new Dictionary<string, string> { ["path"] = "skills.json" }));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(response);
        Assert.AreEqual(2, response.Imported);
        Assert.IsEmpty(response.Rejected);
        Assert.IsNotNull(receivedValues);
        Assert.AreEqual("skills.json", receivedValues["path"]);
        _importerCatalog.VerifyAll();
        _skillService.VerifyAll();
    }

    [TestMethod]
    public void Should_RejectOnlyTheRecordsTheCreationRejects_When_SomeRecordsAreInvalid()
    {
        var importer = new DummyImporter("json", [new ImporterParameter("path", "JSON file path",
            ParameterType.FilePath, true)], _ => new ImportReadResult([
            new ImportedSkill(1, "FIRE1", "Fire blast", "Throws a ball of fire at the rival.", "Fire", 3),
            new ImportedSkill(2, "ICE01", "Ice wall", "Raises a wall of ice in front of you.", "Ice", 2),
            new ImportedSkill(3, "BAD01", "X", "Short", "Wind", 9),
        ], []));
        _importerCatalog.Setup(c => c.GetImporters()).Returns([importer]);
        _skillService.Setup(s => s.CreateImportedSkill(It.IsAny<Guid>(), It.Is<CreateSkillRequest>(r => r.Code == "FIRE1"), It.IsAny<string>()))
            .Returns((CreateSkill("FIRE1"), new Notification()));
        var duplicated = new Notification();
        duplicated.AddError("El código ya está registrado.", NotificationErrorKind.Conflict);
        _skillService.Setup(s => s.CreateImportedSkill(It.IsAny<Guid>(), It.Is<CreateSkillRequest>(r => r.Code == "ICE01"), It.IsAny<string>()))
            .Returns((null, duplicated));
        var invalid = new Notification();
        invalid.AddError("El nombre debe tener entre 3 y 40 caracteres.");
        invalid.AddError("La dificultad debe estar entre 1 y 5.");
        _skillService.Setup(s => s.CreateImportedSkill(It.IsAny<Guid>(), It.Is<CreateSkillRequest>(r => r.Code == "BAD01"), It.IsAny<string>()))
            .Returns((null, invalid));
        var service = CreateService();

        var (response, notification) = service.Import(Guid.NewGuid(), "json",
            new ImportSkillsRequest(new Dictionary<string, string> { ["path"] = "skills.json" }));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(response);
        Assert.AreEqual(1, response.Imported);
        Assert.HasCount(2, response.Rejected);
        Assert.AreEqual(2, response.Rejected[0].Position);
        Assert.AreEqual("ICE01", response.Rejected[0].Code);
        Assert.AreEqual("El código ya está registrado.", response.Rejected[0].Reason);
        Assert.AreEqual(3, response.Rejected[1].Position);
        Assert.AreEqual("BAD01", response.Rejected[1].Code);
        Assert.AreEqual("El nombre debe tener entre 3 y 40 caracteres. La dificultad debe estar entre 1 y 5.",
            response.Rejected[1].Reason);
        _skillService.VerifyAll();
    }

    [TestMethod]
    public void Should_ListRejectionsOfTheImporterAndTheCreationByPosition_When_BothRejectRecords()
    {
        var importer = new DummyImporter("json", [new ImporterParameter("path", "JSON file path",
            ParameterType.FilePath, true)], _ => new ImportReadResult([
            new ImportedSkill(2, "FIRE1", "Fire blast", "Throws a ball of fire at the rival.", "Fire", 3),
            new ImportedSkill(3, "ICE01", "Ice wall", "Raises a wall of ice in front of you.", "Ice", 2),
        ], [new ImportRejection(4, "Difficulty is not a number."), new ImportRejection(1, "Code is missing.")]));
        _importerCatalog.Setup(c => c.GetImporters()).Returns([importer]);
        _skillService.Setup(s => s.CreateImportedSkill(It.IsAny<Guid>(), It.Is<CreateSkillRequest>(r => r.Code == "FIRE1"), It.IsAny<string>()))
            .Returns((CreateSkill("FIRE1"), new Notification()));
        var duplicated = new Notification();
        duplicated.AddError("El código ya está registrado.", NotificationErrorKind.Conflict);
        _skillService.Setup(s => s.CreateImportedSkill(It.IsAny<Guid>(), It.Is<CreateSkillRequest>(r => r.Code == "ICE01"), It.IsAny<string>()))
            .Returns((null, duplicated));
        var service = CreateService();

        var (response, notification) = service.Import(Guid.NewGuid(), "json",
            new ImportSkillsRequest(new Dictionary<string, string> { ["path"] = "skills.json" }));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(response);
        Assert.AreEqual(1, response.Imported);
        CollectionAssert.AreEqual(new[] { 1, 3, 4 }, response.Rejected.Select(r => r.Position).ToArray());
        Assert.IsNull(response.Rejected[0].Code);
        Assert.AreEqual("Code is missing.", response.Rejected[0].Reason);
        Assert.AreEqual("ICE01", response.Rejected[1].Code);
        Assert.IsNull(response.Rejected[2].Code);
        Assert.AreEqual("Difficulty is not a number.", response.Rejected[2].Reason);
        _skillService.VerifyAll();
    }

    [TestMethod]
    public void Should_ReturnValidationErrorAndNotCreateSkills_When_ImporterCannotReadTheSource()
    {
        var importer = new DummyImporter("json", [new ImporterParameter("path", "JSON file path",
            ParameterType.FilePath, true)], _ => throw new ImportSourceException("The file does not exist."));
        _importerCatalog.Setup(c => c.GetImporters()).Returns([importer]);
        var service = CreateService();

        var (response, notification) = service.Import(Guid.NewGuid(), "json",
            new ImportSkillsRequest(new Dictionary<string, string> { ["path"] = "missing.json" }));

        Assert.IsNull(response);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors[0].Kind);
        Assert.AreEqual("The file does not exist.", notification.Errors[0].Message);
        _skillService.VerifyNoOtherCalls();
    }

    private static Skill CreateSkill(string code)
    {
        var (skill, _) = Skill.Create(code, "Some skill", "A description with enough characters.", "Category", 1);
        Assert.IsNotNull(skill);
        return skill;
    }

    [TestMethod]
    public void Should_CreateEachSkillAsImportedByActorWithTheImporterName_When_ImportRuns()
    {
        var actorId = Guid.NewGuid();
        var importer = new DummyImporter("Json", [], _ => new ImportReadResult([
            new ImportedSkill(1, "FIRE1", "Fire blast", "Throws a ball of fire at the rival.", "Fire", 3),
        ], []));
        _importerCatalog.Setup(c => c.GetImporters()).Returns([importer]);
        _skillService.Setup(s => s.CreateImportedSkill(actorId, It.Is<CreateSkillRequest>(r => r.Code == "FIRE1"),
                "Json"))
            .Returns((CreateSkill("FIRE1"), new Notification()));

        var (response, notification) = CreateService().Import(actorId, "json",
            new ImportSkillsRequest(new Dictionary<string, string>()));

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(1, response!.Imported);
        _skillService.VerifyAll();
    }
}
