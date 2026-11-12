namespace Models;

public class CreateUserRequest(
    string name,
    string lastName,
    string email,
    string nickname,
    string password,
    DateOnly birthDate,
    string role)
{
    public string Name { get; } = name;

    public string LastName { get; } = lastName;

    public string Email { get; } = email;

    public string Nickname { get; } = nickname;

    public string Password { get; } = password;

    public DateOnly BirthDate { get; } = birthDate;

    public string Role { get; } = role;
}
