namespace Domain.Shared.Validation;

public class Notification
{
    private readonly List<NotificationError> _errors = [];

    public IReadOnlyList<NotificationError> Errors => _errors;

    public bool HasErrors => _errors.Count > 0;

    public void AddError(string message, NotificationErrorKind kind = NotificationErrorKind.Validation)
    {
        _errors.Add(new NotificationError(kind, message));
    }

    public void Merge(Notification other)
    {
        _errors.AddRange(other.Errors);
    }
}
