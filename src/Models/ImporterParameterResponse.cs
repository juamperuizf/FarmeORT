namespace Models;

public class ImporterParameterResponse(string name, string label, string type, bool isRequired)
{
    public string Name { get; } = name;

    public string Label { get; } = label;

    public string Type { get; } = type;

    public bool IsRequired { get; } = isRequired;
}
