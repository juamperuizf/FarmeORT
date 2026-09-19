namespace Models;

public class RegisterUserRequest(
    string name,
    string surname,
    string email,
    string nickname,
    string password,
    DateOnly birthday)
{
    public string Name { get; } = name;

    public string Surname { get; } = surname;

    public string Email { get; } = email;

    public string Nickname { get; } = nickname;

    public string Password { get; } = password;

    public DateOnly Birthday { get; } = birthday;
}
