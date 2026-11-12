namespace Models;

public class ImporterResponse(string name, IReadOnlyList<ImporterParameterResponse> parameters)
{
    public string Name { get; } = name;

    public IReadOnlyList<ImporterParameterResponse> Parameters { get; } = parameters;
}
