using Domain.Shared.Validation;

namespace Domain.Entities;

public class Skill
{
    private Skill()
    {
    }

    private Skill(string code, string name, string description, string category, int difficulty)
    {
        Id = Guid.NewGuid();
        Code = code;
        Name = name;
        Description = description;
        Category = category;
        Difficulty = difficulty;
        IsActive = true;
    }

    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public int Difficulty { get; private set; }
    public bool IsActive { get; private set; }

    public static (Skill? Skill, Notification Notification) Create(string code, string name, string description,
        string category, int difficulty)
    {
        var notification = new Notification();

        ValidateCode(code, notification);
        ValidateName(name, notification);
        ValidateDescription(description, notification);
        ValidateCategory(category, notification);
        ValidateDifficulty(difficulty, notification);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        var skill = new Skill(code, name, description, category, difficulty);
        return (skill, notification);
    }

    public Notification Update(string name, string description, string category, int difficulty, bool isActive)
    {
        var notification = new Notification();

        ValidateName(name, notification);
        ValidateDescription(description, notification);
        ValidateCategory(category, notification);
        ValidateDifficulty(difficulty, notification);

        if(notification.HasErrors)
        {
            return notification;
        }

        Name = name;
        Description = description;
        Category = category;
        Difficulty = difficulty;
        IsActive = isActive;
        return notification;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    private static void ValidateCode(string value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("El código no puede ser nulo ni vacío.");
            return;
        }

        if(value.Length < 5 || value.Length > 20)
        {
            notification.AddError("El código debe tener entre 5 y 20 caracteres.");
        }

        if(!value.All(char.IsLetterOrDigit))
        {
            notification.AddError("El código debe ser alfanumérico y no puede contener espacios.");
        }
    }

    private static void ValidateName(string value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("El nombre no puede ser nulo ni vacío.");
            return;
        }

        if(value.Length < 3 || value.Length > 40)
        {
            notification.AddError("El nombre debe tener entre 3 y 40 caracteres.");
        }
    }

    private static void ValidateDescription(string value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("La descripción no puede ser nula ni vacía.");
            return;
        }

        if(value.Length < 20 || value.Length > 300)
        {
            notification.AddError("La descripción debe tener entre 20 y 300 caracteres.");
        }
    }

    private static void ValidateCategory(string value, Notification notification)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            notification.AddError("La categoría no puede ser nula ni vacía.");
        }
    }

    private static void ValidateDifficulty(int value, Notification notification)
    {
        if(value < 1 || value > 5)
        {
            notification.AddError("La dificultad debe estar entre 1 y 5.");
        }
    }
}
