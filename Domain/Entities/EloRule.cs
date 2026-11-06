using Domain.Shared.Validation;

namespace Domain.Entities;

public class EloRule
{
    private const int MinimumNameLength = 3;
    private const int MaximumNameLength = 30;
    private const int MinimumKFactor = 0;
    private const int MaximumKFactor = 64;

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
        var notification = new Notification();

        ValidateName(name, notification);
        ValidateKFactor(kFactor, notification);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        return (new EloRule(name.Trim(), kFactor), notification);
    }

    public Notification Update(string name, int kFactor)
    {
        var notification = new Notification();

        ValidateName(name, notification);
        ValidateKFactor(kFactor, notification);

        if(notification.HasErrors)
        {
            return notification;
        }

        Name = name.Trim();
        KFactor = kFactor;
        return notification;
    }

    private static void ValidateName(string value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("Name can't be null or empty.");
            return;
        }

        var trimmedLength = value.Trim().Length;
        if(trimmedLength < MinimumNameLength || trimmedLength > MaximumNameLength)
        {
            notification.AddError("Name needs to be between 3 and 30 characters.");
        }
    }

    private static void ValidateKFactor(int value, Notification notification)
    {
        if(value < MinimumKFactor || value > MaximumKFactor)
        {
            notification.AddError("K factor needs to be between 0 and 64.");
        }
    }
}
