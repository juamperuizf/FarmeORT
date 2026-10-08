namespace IDataAccess;

public class UserFilter(string? name, string? lastName, string? nickname)
{
    public string? Name { get; } = name;

    public string? LastName { get; } = lastName;

    public string? Nickname { get; } = nickname;
}
