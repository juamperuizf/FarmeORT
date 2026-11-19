namespace Models;

public class UpdateUserRequest(
    string name,
    string lastName,
    string email,
    string nickname,
    DateOnly birthDate,
    string role)
{
    public string Name { get; } = name;

    public string LastName { get; } = lastName;

    public string Email { get; } = email;

    public string Nickname { get; } = nickname;

    public DateOnly BirthDate { get; } = birthDate;

    public string Role { get; } = role;
}
