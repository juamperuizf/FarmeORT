using ImporterContract;
using JsonImporter;

namespace TestPlugins;

[TestClass]
public class JsonSkillImporterTests
{
    private string _directory = string.Empty;

    [TestInitialize]
    public void CreateDirectory()
    {
        _directory = Path.Combine(Path.GetTempPath(), "farmeort-json-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
    }

    [TestCleanup]
    public void DeleteDirectory()
    {
        Directory.Delete(_directory, true);
    }

    private ImportReadResult ReadFile(string content)
    {
        var path = Path.Combine(_directory, "skills.json");
        File.WriteAllText(path, content);
        return new JsonSkillImporter().Read(new Dictionary<string, string> { ["path"] = path });
    }

    [TestMethod]
    public void Should_DeclareItsNameAndTheFilePathParameter_When_AskedForItsDescription()
    {
        var importer = new JsonSkillImporter();

        Assert.AreEqual("json", importer.Name);
        Assert.HasCount(1, importer.Parameters);
        Assert.AreEqual("path", importer.Parameters[0].Name);
        Assert.AreEqual(ParameterType.FilePath, importer.Parameters[0].Type);
        Assert.IsTrue(importer.Parameters[0].IsRequired);
    }

    [TestMethod]
    public void Should_ReadEverySkillWithItsPosition_When_FileHasValidRecords()
    {
        var result = ReadFile("""
            [
              { "code": "FIRE1", "name": "Fire blast", "description": "Throws a ball of fire.", "category": "Fire", "difficulty": 3 },
              { "code": "ICE01", "name": "Ice wall", "description": "Raises a wall of ice.", "category": "Ice", "difficulty": 2 }
            ]
            """);

        Assert.IsEmpty(result.Rejections);
        Assert.HasCount(2, result.Skills);
        Assert.AreEqual(new ImportedSkill(1, "FIRE1", "Fire blast", "Throws a ball of fire.", "Fire", 3),
            result.Skills[0]);
        Assert.AreEqual(2, result.Skills[1].Position);
        Assert.AreEqual("ICE01", result.Skills[1].Code);
    }

    [TestMethod]
    public void Should_ReturnNothing_When_FileHasAnEmptyArray()
    {
        var result = ReadFile("[]");

        Assert.IsEmpty(result.Skills);
        Assert.IsEmpty(result.Rejections);
    }

    [TestMethod]
    public void Should_RejectOnlyTheBadRecords_When_SomeRecordsAreIncomplete()
    {
        var result = ReadFile("""
            [
              { "code": "FIRE1", "name": "Fire blast", "description": "Throws a ball of fire.", "category": "Fire", "difficulty": 3 },
              { "code": "ICE01", "name": "Ice wall", "category": "Ice", "difficulty": "high" },
              "not an object"
            ]
            """);

        Assert.HasCount(1, result.Skills);
        Assert.AreEqual(1, result.Skills[0].Position);
        Assert.HasCount(2, result.Rejections);
        Assert.AreEqual(2, result.Rejections[0].Position);
        Assert.AreEqual("Field 'description' is missing or is not text. "
            + "Field 'difficulty' is missing or is not a whole number.", result.Rejections[0].Reason);
        Assert.AreEqual(3, result.Rejections[1].Position);
        Assert.AreEqual("The record must be a JSON object.", result.Rejections[1].Reason);
    }

    [TestMethod]
    public void Should_IgnoreUnknownFields_When_RecordsHaveExtraData()
    {
        var result = ReadFile("""
            [ { "code": "FIRE1", "name": "Fire blast", "description": "Throws a ball of fire.", "category": "Fire", "difficulty": 3, "author": "someone" } ]
            """);

        Assert.HasCount(1, result.Skills);
        Assert.IsEmpty(result.Rejections);
    }

    [TestMethod]
    public void Should_ThrowSourceException_When_FileIsNotValidJson()
    {
        var exception = Assert.Throws<ImportSourceException>(() => ReadFile("{ this is not json"));

        Assert.AreEqual("The file is not valid JSON.", exception.Message);
    }

    [TestMethod]
    public void Should_ThrowSourceException_When_DocumentIsNotAnArray()
    {
        var exception = Assert.Throws<ImportSourceException>(() => ReadFile("""{ "code": "FIRE1" }"""));

        Assert.AreEqual("The JSON document must be an array of skills.", exception.Message);
    }

    [TestMethod]
    public void Should_ThrowSourceException_When_FileDoesNotExist()
    {
        var path = Path.Combine(_directory, "missing.json");
        var importer = new JsonSkillImporter();

        var exception = Assert.Throws<ImportSourceException>(() =>
            importer.Read(new Dictionary<string, string> { ["path"] = path }));

        Assert.AreEqual($"The file '{path}' could not be read.", exception.Message);
    }
}
