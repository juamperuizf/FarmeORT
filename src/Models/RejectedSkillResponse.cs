namespace Models;

public class RejectedSkillResponse(int position, string? code, string reason)
{
    public int Position { get; } = position;

    public string? Code { get; } = code;

    public string Reason { get; } = reason;
}
