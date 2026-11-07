using ImporterContract;

namespace TestFixtureDuplicateImporters;

public class DuplicateNameImporter : ISkillImporter
{
    public string Name => "FIXTURE";

    public IReadOnlyList<ImporterParameter> Parameters => [];

    public ImportReadResult Read(IReadOnlyDictionary<string, string> parameterValues)
    {
        return new ImportReadResult([], []);
    }
}
