namespace Models;

public class ImportSkillsRequest(IReadOnlyDictionary<string, string>? values)
{
    public IReadOnlyDictionary<string, string>? Values { get; } = values;
}
