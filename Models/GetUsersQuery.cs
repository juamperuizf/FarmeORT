namespace Models;

public class GetUsersQuery(
    string? name = null,
    string? lastName = null,
    string? nickname = null,
    string? role = null)
{
    public string? Name { get; } = name;

    public string? LastName { get; } = lastName;

    public string? Nickname { get; } = nickname;

    public string? Role { get; } = role;
}
