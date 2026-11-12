using ImporterContract;

namespace TestFixtureImporters;

public class FailingConstructorFixtureImporter : ISkillImporter
{
    public FailingConstructorFixtureImporter()
    {
        throw new InvalidOperationException("The importer cannot be created.");
    }

    public string Name => "failing-constructor-fixture";

    public IReadOnlyList<ImporterParameter> Parameters => [];

    public ImportReadResult Read(IReadOnlyDictionary<string, string> parameterValues)
    {
        return new ImportReadResult([], []);
    }
}
