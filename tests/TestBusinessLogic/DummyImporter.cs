using ImporterContract;

namespace TestBusinessLogic;

internal sealed class DummyImporter(string name, IReadOnlyList<ImporterParameter> parameters,
    Func<IReadOnlyDictionary<string, string>, ImportReadResult>? read = null) : ISkillImporter
{
    public string Name { get; } = name;

    public IReadOnlyList<ImporterParameter> Parameters { get; } = parameters;

    public ImportReadResult Read(IReadOnlyDictionary<string, string> parameterValues)
    {
        return read is null ? new ImportReadResult([], []) : read(parameterValues);
    }
}
