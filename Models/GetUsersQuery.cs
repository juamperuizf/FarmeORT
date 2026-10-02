namespace Models;

public class GetUsersQuery(string? name = null, string? lastName = null, string? nickname = null)
{
    public string? Name { get; } = name;

    public string? LastName { get; } = lastName;

    public string? Nickname { get; } = nickname;
}
