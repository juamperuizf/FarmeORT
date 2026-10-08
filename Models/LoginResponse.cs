namespace Models;

public class LoginResponse(string token, Guid userId, string role)
{
    public string Token { get; } = token;

    public Guid UserId { get; } = userId;

    public string Role { get; } = role;
}
