namespace Models;

public class ChangeTournamentStatusRequest(string? status, string? reason = null)
{
    public string? Status { get; } = status;

    public string? Reason { get; } = reason;
}
