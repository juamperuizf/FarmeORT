namespace Models;

public class UpdateEloRuleRequest(string name, int kFactor)
{
    public string Name { get; } = name;

    public int KFactor { get; } = kFactor;
}
