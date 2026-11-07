using ImporterContract;

namespace TestFixtureImporters;

internal sealed class InternalFixtureImporter : ISkillImporter
{
    public string Name => "internal-fixture";

    public IReadOnlyList<ImporterParameter> Parameters => [];

    public ImportReadResult Read(IReadOnlyDictionary<string, string> parameterValues)
    {
        return new ImportReadResult([], []);
    }
}
