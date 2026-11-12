namespace Models;

public class EloRuleResponse(Guid id, string name, int kFactor)
{
    public Guid Id { get; } = id;

    public string Name { get; } = name;

    public int KFactor { get; } = kFactor;
}
