namespace Models;

public class ErrorResponse(IReadOnlyList<string> errors)
{
    public IReadOnlyList<string> Errors { get; } = errors;
}
