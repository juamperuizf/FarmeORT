namespace Domain.Shared.Validation;

public class Notification
{
    private readonly List<string> _errors = [];

    public IReadOnlyList<string> Errors => _errors;

    public bool HasErrors => _errors.Count > 0;

    public void AddError(string message)
    {
        _errors.Add(message);
    }

    public void Merge(Notification other)
    {
        _errors.AddRange(other.Errors);
    }
}
