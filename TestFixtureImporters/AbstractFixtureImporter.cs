using ImporterContract;

namespace TestFixtureImporters;

public abstract class AbstractFixtureImporter : ISkillImporter
{
    public abstract string Name { get; }

    public IReadOnlyList<ImporterParameter> Parameters => [];

    public ImportReadResult Read(IReadOnlyDictionary<string, string> parameterValues)
    {
        return new ImportReadResult([], []);
    }
}
