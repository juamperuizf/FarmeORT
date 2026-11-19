namespace Models;

public class CreateEloRuleRequest(string name, int kFactor)
{
    public string Name { get; } = name;

    public int KFactor { get; } = kFactor;
}
