namespace Models;

public class ChangeTournamentStatusRequest(string? status)
{
    public string? Status { get; } = status;
}
