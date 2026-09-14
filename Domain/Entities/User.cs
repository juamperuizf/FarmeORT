using System.Net.Mail;
using Domain.Enums;
namespace Domain.Entities;

public class User
{
    private const int InitialElo = 1200;
    private const int MinimumAge = 13;

    private string _name = string.Empty;
    private string _surname = string.Empty;
    private string _email = string.Empty;
    private string _nickname = string.Empty;
    private DateOnly _birthday;

    private User()
    {
    }

    public User(string name, string surname, string email, string nickname,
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

    public string Name
    {
        get => _name;
        private set
        {
            ValidateName(value, nameof(Name));
            _name = value;
        }
    }

    public string Surname
    {
        get => _surname;
        private set
        {
            ValidateSurname(value, nameof(Surname));
            _surname = value;
        }
    }

    public string Email
    {
        get => _email;
        private set
        {
            ValidateEmail(value, nameof(Email));
            _email = value;
        }
    }

    public string Nickname
    {
        get => _nickname;
        private set
        {
            ValidateNickname(value, nameof(Nickname));
            _nickname = value;
        }
    }

    public string PasswordHash { get; private set; } = string.Empty;

    public DateOnly Birthday
    {
        get => _birthday;
        private set
        {
            ValidateBirthday(value, nameof(Birthday));
            _birthday = value;
        }
    }

    public Role Role { get; private set; }
    public int Elo { get; private set; }

    private void ValidateName(string value, string field)
    {
        EnsureNotEmpty(value, field);
    }

    private void ValidateSurname(string value, string field)
    {
        EnsureNotEmpty(value, field);
        EnsureLengthInRange(value, 3, 25, "Surname needs to be between 3 and 25 characters.", field);
    }

    private void ValidateEmail(string value, string field)
    {
        EnsureNotEmpty(value, field);
        if(!MailAddress.TryCreate(value, out _))
        {
            throw new ArgumentException("Email does not have a valid format.", field);
        }
    }

    private void ValidateNickname(string value, string field)
    {
        EnsureNotEmpty(value, field);
        EnsureLengthInRange(value, 3, 20, "Nickname has to be between 3 and 20 characters.", field);
        if(!value.All(char.IsLetterOrDigit))
        {
            throw new ArgumentException("Nickname has to be alphanumeric and without spaces.", field);
        }
    }

    private void ValidateBirthday(DateOnly value, string field)
    {
        if(GetAge(value) < MinimumAge)
        {
            throw new ArgumentException("User needs to be 13 or older.", field);
        }
    }

    private static void EnsureNotEmpty(string value, string field)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentNullException(field, $"{field} cant be null or empty.");
        }
    }

    private static void EnsureLengthInRange(string value, int min, int max, string errorMessage, string field)
    {
        if(value.Length < min || value.Length > max)
        {
            throw new ArgumentException(errorMessage, field);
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
