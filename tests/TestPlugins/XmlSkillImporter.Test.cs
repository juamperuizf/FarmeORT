using ImporterContract;
using XmlSkillImporter;

namespace TestPlugins;

[TestClass]
public class XmlSkillImporterTests
{
    private string _directory = string.Empty;

    [TestInitialize]
    public void CreateDirectory()
    {
        _directory = Path.Combine(Path.GetTempPath(), "farmeort-xml-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
    }

    [TestCleanup]
    public void DeleteDirectory()
    {
        Directory.Delete(_directory, true);
    }

    private ImportReadResult ReadFile(string content)
    {
        var path = Path.Combine(_directory, "skills.xml");
        File.WriteAllText(path, content);
        return new XmlImporter().Read(new Dictionary<string, string> { ["path"] = path });
    }

    [TestMethod]
    public void Should_DeclareItsNameAndTheFilePathParameter_When_AskedForItsDescription()
    {
        var importer = new XmlImporter();

        Assert.AreEqual("xml", importer.Name);
        Assert.HasCount(1, importer.Parameters);
        Assert.AreEqual("path", importer.Parameters[0].Name);
        Assert.AreEqual(ParameterType.FilePath, importer.Parameters[0].Type);
        Assert.IsTrue(importer.Parameters[0].IsRequired);
    }

    [TestMethod]
    public void Should_ReadEverySkillWithItsPosition_When_FileHasValidRecords()
    {
        var result = ReadFile("""
            <skills>
              <skill>
                <code>FIRE1</code>
                <name>Fire blast</name>
                <description>Throws a ball of fire.</description>
                <category>Fire</category>
                <difficulty>3</difficulty>
              </skill>
              <skill>
                <code>ICE01</code>
                <name>Ice wall</name>
                <description>Raises a wall of ice.</description>
                <category>Ice</category>
                <difficulty>2</difficulty>
              </skill>
            </skills>
            """);

        Assert.IsEmpty(result.Rejections);
        Assert.HasCount(2, result.Skills);
        Assert.AreEqual(new ImportedSkill(1, "FIRE1", "Fire blast", "Throws a ball of fire.", "Fire", 3),
            result.Skills[0]);
        Assert.AreEqual(2, result.Skills[1].Position);
        Assert.AreEqual("ICE01", result.Skills[1].Code);
    }

    [TestMethod]
    public void Should_ReturnNothing_When_RootHasNoSkills()
    {
        var result = ReadFile("<skills />");

        Assert.IsEmpty(result.Skills);
        Assert.IsEmpty(result.Rejections);
    }

    [TestMethod]
    public void Should_TrimTheValues_When_TheFileIsIndentedAroundThem()
    {
        var result = ReadFile("""
            <skills>
              <skill>
                <code>
                  FIRE1
                </code>
                <name> Fire blast </name>
                <description>Throws a ball of fire.</description>
                <category>Fire</category>
                <difficulty> 3 </difficulty>
              </skill>
            </skills>
            """);

        Assert.HasCount(1, result.Skills);
        Assert.AreEqual("FIRE1", result.Skills[0].Code);
        Assert.AreEqual("Fire blast", result.Skills[0].Name);
        Assert.AreEqual(3, result.Skills[0].Difficulty);
    }

    [TestMethod]
    public void Should_RejectOnlyTheBadRecords_When_SomeRecordsAreIncomplete()
    {
        var result = ReadFile("""
            <skills>
              <skill>
                <code>FIRE1</code>
                <name>Fire blast</name>
                <description>Throws a ball of fire.</description>
                <category>Fire</category>
                <difficulty>3</difficulty>
              </skill>
              <skill>
                <code>ICE01</code>
                <name>Ice wall</name>
                <category>Ice</category>
                <difficulty>high</difficulty>
              </skill>
              <weapon />
              <skill>
                <code>WIND1</code>
                <name>Wind gust</name>
                <description>Pushes the rival away.</description>
                <category>Wind</category>
              </skill>
            </skills>
            """);

        Assert.HasCount(1, result.Skills);
        Assert.AreEqual(1, result.Skills[0].Position);
        Assert.HasCount(3, result.Rejections);
        Assert.AreEqual(2, result.Rejections[0].Position);
        Assert.AreEqual("El elemento 'description' falta o está vacío. "
            + "El elemento 'difficulty' falta o no es un número entero.", result.Rejections[0].Reason);
        Assert.AreEqual(3, result.Rejections[1].Position);
        Assert.AreEqual("El elemento 'weapon' no es un 'skill'.", result.Rejections[1].Reason);
        Assert.AreEqual(4, result.Rejections[2].Position);
        Assert.AreEqual("El elemento 'difficulty' falta o no es un número entero.", result.Rejections[2].Reason);
    }

    [TestMethod]
    public void Should_IgnoreUnknownElements_When_RecordsHaveExtraData()
    {
        var result = ReadFile("""
            <skills>
              <skill>
                <code>FIRE1</code>
                <name>Fire blast</name>
                <description>Throws a ball of fire.</description>
                <category>Fire</category>
                <difficulty>3</difficulty>
                <author>someone</author>
              </skill>
            </skills>
            """);

        Assert.HasCount(1, result.Skills);
        Assert.IsEmpty(result.Rejections);
    }

    [TestMethod]
    public void Should_ThrowSourceException_When_FileIsNotValidXml()
    {
        var exception = Assert.Throws<ImportSourceException>(() => ReadFile("<skills><skill>"));

        Assert.AreEqual("El archivo no es un XML válido.", exception.Message);
    }

    [TestMethod]
    public void Should_ThrowSourceException_When_RootElementIsNotSkills()
    {
        var exception = Assert.Throws<ImportSourceException>(() => ReadFile("<catalog />"));

        Assert.AreEqual("El elemento raíz del XML debe ser 'skills'.", exception.Message);
    }

    [TestMethod]
    public void Should_ThrowSourceException_When_FileDeclaresADocumentTypeDefinition()
    {
        var exception = Assert.Throws<ImportSourceException>(() => ReadFile("""
            <!DOCTYPE skills [ <!ENTITY secret SYSTEM "file:///c:/windows/win.ini"> ]>
            <skills>&secret;</skills>
            """));

        Assert.AreEqual("El archivo no es un XML válido.", exception.Message);
    }

    [TestMethod]
    public void Should_ThrowSourceException_When_FileDoesNotExist()
    {
        var path = Path.Combine(_directory, "missing.xml");
        var importer = new XmlImporter();

        var exception = Assert.Throws<ImportSourceException>(() =>
            importer.Read(new Dictionary<string, string> { ["path"] = path }));

        Assert.AreEqual($"No se pudo leer el archivo '{path}'.", exception.Message);
    }
}
