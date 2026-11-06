using Domain.Shared.Validation;

namespace Domain.Entities;

public class EloRule
{
    private EloRule()
    {
    }

    private EloRule(string name, int kFactor)
    {
        Id = Guid.NewGuid();
        Name = name;
        KFactor = kFactor;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public int KFactor { get; private set; }

    public static (EloRule? Rule, Notification Notification) Create(string name, int kFactor)
    {
        return (new EloRule(name, kFactor), new Notification());
    }

    public Notification Update(string name, int kFactor)
    {
        Name = name;
        KFactor = kFactor;
        return new Notification();
    }
}
