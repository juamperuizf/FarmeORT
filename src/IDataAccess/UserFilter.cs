using Domain.Enums;

namespace IDataAccess;

public class UserFilter(string? name, string? lastName, string? nickname, Role? role = null)
{
    public string? Name { get; } = name;

    public string? LastName { get; } = lastName;

    public string? Nickname { get; } = nickname;

    public Role? Role { get; } = role;
}
