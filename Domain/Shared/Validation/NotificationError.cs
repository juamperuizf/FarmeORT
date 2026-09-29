namespace Domain.Shared.Validation;

public sealed class NotificationError(NotificationErrorKind kind, string message)
{
    public NotificationErrorKind Kind { get; } = kind;

    public string Message { get; } = message;
}
