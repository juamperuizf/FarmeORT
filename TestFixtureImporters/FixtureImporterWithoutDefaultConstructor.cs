using ImporterContract;

namespace TestFixtureImporters;

public class FixtureImporterWithoutDefaultConstructor(string name) : ISkillImporter
{
    public string Name { get; } = name;

    public IReadOnlyList<ImporterParameter> Parameters => [];

    public ImportReadResult Read(IReadOnlyDictionary<string, string> parameterValues)
    {
        return new ImportReadResult([], []);
    }
}
