using ImporterContract;

namespace TestFixtureImporters;

public class FixtureImporter : ISkillImporter
{
    public string Name => "fixture";

    public IReadOnlyList<ImporterParameter> Parameters =>
        [new ImporterParameter("path", "Fixture file path", ParameterType.FilePath, true)];

    public ImportReadResult Read(IReadOnlyDictionary<string, string> parameterValues)
    {
        return new ImportReadResult([], []);
    }
}
