using System.Net.Mail;
using Domain.Enums;
namespace Domain.Entities;

public class User
{
    private User()
    {
    }

    private const int InitialElo = 1200;
    private const int MinimumAge = 13;

    public User(string name, string surname, string email, string nickname,
        string passwordHash, DateOnly birthday, Role role)
    {
        if(string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("El nombre no puede estar vacío.", nameof(name));
        }

        if(surname.Length is < 3 or > 25)
        {
            throw new ArgumentException("El apellido debe tener entre 3 y 25 caracteres.", nameof(surname));
        }

        if(!MailAddress.TryCreate(email, out _))
        {
            throw new ArgumentException("El email no tiene un formato válido.", nameof(email));
        }

        if(nickname.Length is < 3 or > 20)
        {
            throw new ArgumentException("El nickname debe tener entre 3 y 20 caracteres.", nameof(nickname));
        }

        if(!nickname.All(char.IsLetterOrDigit))
        {
            throw new ArgumentException("El nickname debe ser alfanumérico y sin espacios.", nameof(nickname));
        }

        if(GetAge(birthday) < MinimumAge)
        {
            throw new ArgumentException("El jugador debe tener 13 años o más.", nameof(birthday));
        }

        Id = Guid.NewGuid();
        Name = name;
        Surname = surname;
        Email = email;
        Nickname = nickname;
        PasswordHash = passwordHash;
        Birthday = birthday;
        Role = role;
        Elo = InitialElo;
    }

    private static int GetAge(DateOnly birthday)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var age = today.Year - birthday.Year;
        if(birthday > today.AddYears(-age))
        {
            age--;
        }

        return age;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Surname { get; private set; } = string.Empty;
    public string Nickname { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateOnly Birthday { get; private set; }
    public Role Role { get; private set; }
    public int Elo { get; private set; }
}
