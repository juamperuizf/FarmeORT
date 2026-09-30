namespace Domain.Shared.Validation;

public enum NotificationErrorKind
{
#pragma warning disable SA1602
    Validation,
    NotFound,
    Conflict,
    AuthenticationFailed,
    Forbidden,
#pragma warning restore SA1602
}
