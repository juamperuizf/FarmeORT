using System.Net.Mail;
using Domain.Enums;
using Domain.Shared.Validation;
namespace Domain.Entities;

public class User
{
    private const int InitialElo = 1200;
    private const int MinimumAge = 13;

    private User()
    {
    }

    private User(string name, string surname, string email, string nickname,
        string passwordHash, DateOnly birthday, Role role)
    {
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

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Surname { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string Nickname { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public DateOnly Birthday { get; private set; }

    public Role Role { get; private set; }

    public int Elo { get; private set; }

    public bool IsActive { get; private set; } = true;

    public void Deactivate()
    {
        IsActive = false;
    }

    public static (User? User, Notification Notification) Create(string name, string surname, string email,
        string nickname, string passwordHash, DateOnly birthday, Role role)
    {
        var notification = ValidateData(name, surname, email, nickname, birthday);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        var user = new User(name, surname, email, nickname, passwordHash, birthday, role);
        return (user, notification);
    }

    public Notification Update(string name, string surname, string email, string nickname, DateOnly birthday,
        Role role)
    {
        var notification = ValidateData(name, surname, email, nickname, birthday);
        if(notification.HasErrors)
        {
            return notification;
        }

        Name = name;
        Surname = surname;
        Email = email;
        Nickname = nickname;
        Birthday = birthday;
        Role = role;
        return notification;
    }

    public Notification UpdateElo(int newElo)
    {
        var notification = new Notification();
        if(newElo < 100)
        {
            notification.AddError("El ELO no puede ser menor que 100.");
            return notification;
        }

        Elo = newElo;
        return notification;
    }

    private static Notification ValidateData(string name, string surname, string email, string nickname,
        DateOnly birthday)
    {
        var notification = new Notification();

        ValidateName(name, notification);
        ValidateSurname(surname, notification);
        ValidateEmail(email, notification);
        ValidateNickname(nickname, notification);
        ValidateBirthday(birthday, notification);

        return notification;
    }

    private static void ValidateName(string value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("El nombre no puede ser nulo ni vacío.");
        }
    }

    private static void ValidateSurname(string value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("El apellido no puede ser nulo ni vacío.");
            return;
        }

        if(value.Length < 3 || value.Length > 25)
        {
            notification.AddError("El apellido debe tener entre 3 y 25 caracteres.");
        }
    }

    private static void ValidateEmail(string value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("El correo electrónico no puede ser nulo ni vacío.");
            return;
        }

        if(!MailAddress.TryCreate(value, out _))
        {
            notification.AddError("El correo electrónico no tiene un formato válido.");
        }
    }

    private static void ValidateNickname(string value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("El nickname no puede ser nulo ni vacío.");
            return;
        }

        if(value.Length < 3 || value.Length > 20)
        {
            notification.AddError("El nickname debe tener entre 3 y 20 caracteres.");
        }

        if(!value.All(char.IsLetterOrDigit))
        {
            notification.AddError("El nickname debe ser alfanumérico y no puede contener espacios.");
        }
    }

    private static void ValidateBirthday(DateOnly value, Notification notification)
    {
        if(value == default)
        {
            notification.AddError("La fecha de nacimiento no puede estar vacía.");
            return;
        }

        if(GetAge(value) < MinimumAge)
        {
            notification.AddError("El usuario debe tener 13 años o más.");
        }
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
}
