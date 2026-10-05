namespace Models;

public class ChangeEnrollmentStatusRequest(string? status)
{
    public string? Status { get; } = status;
}
