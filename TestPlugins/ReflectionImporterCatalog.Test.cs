using PluginLoader;

namespace TestPlugins;

[TestClass]
public class ReflectionImporterCatalogTests
{
    private string _pluginsDirectory = string.Empty;

    [TestInitialize]
    public void CreatePluginsDirectory()
    {
        _pluginsDirectory = Path.Combine(Path.GetTempPath(), "farmeort-plugins-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_pluginsDirectory);
    }

    [TestCleanup]
    public void DeletePluginsDirectory()
    {
        try
        {
            Directory.Delete(_pluginsDirectory, true);
        }
        catch(IOException)
        {
            // Loaded assemblies stay locked until the test process ends; the folder is temporary.
        }
        catch(UnauthorizedAccessException)
        {
            // Same as above.
        }
    }

    private static void CopyFixture(string assemblyName, string directory)
    {
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", assemblyName + ".dll"),
            Path.Combine(directory, assemblyName + ".dll"));
    }

    [TestMethod]
    public void Should_KeepOnlyTheFirstImporter_When_TwoImportersShareTheNameIgnoringCase()
    {
        CopyFixture("TestFixtureImporters", _pluginsDirectory);
        CopyFixture("TestFixtureDuplicateImporters", _pluginsDirectory);
        var catalog = new ReflectionImporterCatalog(_pluginsDirectory);

        var importers = catalog.GetImporters();

        Assert.HasCount(1, importers);
        Assert.AreEqual("FIXTURE", importers[0].Name);
    }

    [TestMethod]
    public void Should_IgnoreTypesThatCannotBeCreated_When_AssemblyAlsoHasAValidImporter()
    {
        CopyFixture("TestFixtureImporters", _pluginsDirectory);
        var catalog = new ReflectionImporterCatalog(_pluginsDirectory);

        var importers = catalog.GetImporters();

        Assert.HasCount(1, importers);
        Assert.AreEqual("fixture", importers[0].Name);
        Assert.IsFalse(importers.Any(importer => importer.Name == "failing-constructor-fixture"));
        Assert.IsFalse(importers.Any(importer => importer.GetType().Name == "FixtureImporterWithoutDefaultConstructor"));
    }

    [TestMethod]
    public void Should_IgnoreAbstractAndNonPublicTypes_When_AssemblyAlsoHasAValidImporter()
    {
        CopyFixture("TestFixtureImporters", _pluginsDirectory);
        var catalog = new ReflectionImporterCatalog(_pluginsDirectory);

        var importers = catalog.GetImporters();

        CollectionAssert.AreEqual(new[] { "fixture" }, importers.Select(importer => importer.Name).ToArray());
    }

    [TestMethod]
    public void Should_SkipTheFile_When_DllIsNotAnAssembly()
    {
        File.WriteAllText(Path.Combine(_pluginsDirectory, "broken.dll"), "this is not an assembly");
        CopyFixture("TestFixtureImporters", _pluginsDirectory);
        var catalog = new ReflectionImporterCatalog(_pluginsDirectory);

        var importers = catalog.GetImporters();

        Assert.HasCount(1, importers);
        Assert.AreEqual("fixture", importers[0].Name);
    }

    [TestMethod]
    public void Should_FindTheImporter_When_DllIsCopiedAfterTheFirstQuery()
    {
        var catalog = new ReflectionImporterCatalog(_pluginsDirectory);
        var beforeCopy = catalog.GetImporters();

        CopyFixture("TestFixtureImporters", _pluginsDirectory);
        var afterCopy = catalog.GetImporters();

        Assert.IsEmpty(beforeCopy);
        Assert.HasCount(1, afterCopy);
        Assert.AreEqual("fixture", afterCopy[0].Name);
    }

    [TestMethod]
    public void Should_ReturnNoImporters_When_PluginsFolderDoesNotExist()
    {
        var catalog = new ReflectionImporterCatalog(Path.Combine(_pluginsDirectory, "missing"));

        var importers = catalog.GetImporters();

        Assert.IsEmpty(importers);
    }

    [TestMethod]
    public void Should_ReturnTheImporter_When_DllWithAValidImporterIsInTheFolder()
    {
        CopyFixture("TestFixtureImporters", _pluginsDirectory);
        var catalog = new ReflectionImporterCatalog(_pluginsDirectory);

        var importers = catalog.GetImporters();

        Assert.HasCount(1, importers);
        Assert.AreEqual("fixture", importers[0].Name);
        Assert.HasCount(1, importers[0].Parameters);
        Assert.AreEqual("path", importers[0].Parameters[0].Name);
    }
}
