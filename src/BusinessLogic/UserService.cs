using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class UserService(IUserRepository userRepository, IPasswordHasher passwordHasher,
    IEnrollmentRepository enrollmentRepository, ITournamentRepository tournamentRepository,
    IBattleRepository battleRepository) : IUserService
{
    private const int MinimumPasswordLength = 15;
    private const int MaximumPasswordLength = 25;

    public (User? User, Notification Notification) RegisterUser(RegisterUserRequest request)
    {
        return CreateAccount(request.Name, request.LastName, request.Email, request.Nickname, request.Password,
            request.BirthDate, Role.Player);
    }

    public (User? User, Notification Notification) CreateUser(CreateUserRequest request)
    {
        if(!TryParseRole(request.Role, out var role))
        {
            return (null, InvalidRole());
        }

        return CreateAccount(request.Name, request.LastName, request.Email, request.Nickname, request.Password,
            request.BirthDate, role);
    }

    public (User? User, Notification Notification) UpdateUser(Guid actorId, Guid id, UpdateUserRequest request)
    {
        if(actorId == id)
        {
            var forbidden = new Notification();
            forbidden.AddError("Un administrador no puede modificar su propio usuario.", NotificationErrorKind.Forbidden);
            return (null, forbidden);
        }

        var user = userRepository.GetById(id);
        if(user is null)
        {
            var notFound = new Notification();
            notFound.AddError("No se encontró el usuario.", NotificationErrorKind.NotFound);
            return (null, notFound);
        }

        if(!TryParseRole(request.Role, out var role))
        {
            return (null, InvalidRole());
        }

        var conflicts = new Notification();
        if(userRepository.ExistsByEmail(request.Email, id))
        {
            conflicts.AddError("El correo electrónico ya está registrado.", NotificationErrorKind.Conflict);
        }

        if(userRepository.ExistsByNickname(request.Nickname, id))
        {
            conflicts.AddError("El nickname ya está registrado.", NotificationErrorKind.Conflict);
        }

        if(conflicts.HasErrors)
        {
            return (null, conflicts);
        }

        if(role != user.Role)
        {
            var commitments = ValidateActiveCommitments(id);
            if(commitments.HasErrors)
            {
                return (null, commitments);
            }
        }

        var notification = user.Update(request.Name, request.LastName, request.Email, request.Nickname,
            request.BirthDate, role);
        if(notification.HasErrors)
        {
            return (null, notification);
        }

        userRepository.Update(user);

        return (user, notification);
    }

    public Notification DeleteUser(Guid actorId, Guid id)
    {
        if(actorId == id)
        {
            var forbidden = new Notification();
            forbidden.AddError("Un administrador no puede eliminar su propio usuario.", NotificationErrorKind.Forbidden);
            return forbidden;
        }

        var user = userRepository.GetById(id);
        if(user is null)
        {
            var notFound = new Notification();
            notFound.AddError("No se encontró el usuario.", NotificationErrorKind.NotFound);
            return notFound;
        }

        var commitments = ValidateActiveCommitments(id);
        foreach(var battle in battleRepository.GetUnresolvedByPlayerId(id))
        {
            commitments.Merge(battle.ValidateActiveCommitment());
        }

        if(commitments.HasErrors)
        {
            return commitments;
        }

        user.Deactivate();
        userRepository.Update(user);

        return new Notification();
    }

    public IReadOnlyList<User> GetUsers(GetUsersQuery query)
    {
        Role? role = null;
        if(query.Role is not null)
        {
            if(!TryParseRole(query.Role, out var parsedRole))
            {
                return [];
            }

            role = parsedRole;
        }

        var filter = new UserFilter(query.Name, query.LastName, query.Nickname, role);

        return userRepository.GetAll(filter);
    }

    public (User? User, Notification Notification) GetUser(Guid id)
    {
        var user = userRepository.GetById(id);
        var notification = new Notification();
        if(user is null)
        {
            notification.AddError("No se encontró el usuario.", NotificationErrorKind.NotFound);
        }

        return (user, notification);
    }

    private Notification ValidateActiveCommitments(Guid userId)
    {
        var commitments = new Notification();
        foreach(var enrollment in enrollmentRepository.GetByPlayerId(userId))
        {
            commitments.Merge(enrollment.ValidateActiveCommitment());
        }

        foreach(var tournament in tournamentRepository.GetByOrganizerId(userId))
        {
            commitments.Merge(tournament.ValidateActiveOrganizerCommitment());
        }

        return commitments;
    }

    private static bool TryParseRole(string value, out Role role)
    {
        return Enum.TryParse(value, true, out role) && Enum.IsDefined(role);
    }

    private static Notification InvalidRole()
    {
        var notification = new Notification();
        notification.AddError("El rol no es válido.");
        return notification;
    }

    private (User? User, Notification Notification) CreateAccount(string name, string surname, string email,
        string nickname, string password, DateOnly birthday, Role role)
    {
        var notification = new Notification();

        ValidatePassword(password, notification);

        if(userRepository.ExistsByEmail(email))
        {
            notification.AddError("El correo electrónico ya está registrado.", NotificationErrorKind.Conflict);
        }

        if(userRepository.ExistsByNickname(nickname))
        {
            notification.AddError("El nickname ya está registrado.", NotificationErrorKind.Conflict);
        }

        var passwordHash = notification.HasErrors ? string.Empty : passwordHasher.Hash(password);
        var (user, domainNotification) = User.Create(name, surname, email,
            nickname, passwordHash, birthday, role);

        notification.Merge(domainNotification);

        if(notification.HasErrors)
        {
            return (null, notification);
        }

        userRepository.Add(user!);

        return (user, notification);
    }

    private static void ValidatePassword(string password, Notification notification)
    {
        if(string.IsNullOrEmpty(password))
        {
            notification.AddError("La contraseña no puede ser nula ni vacía.");
            return;
        }

        if(password.Length < MinimumPasswordLength || password.Length > MaximumPasswordLength)
        {
            notification.AddError("La contraseña debe tener entre 15 y 25 caracteres.");
        }

        if(!password.Any(char.IsUpper))
        {
            notification.AddError("La contraseña debe tener al menos una letra mayúscula.");
        }

        if(!password.Any(char.IsLower))
        {
            notification.AddError("La contraseña debe tener al menos una letra minúscula.");
        }

        if(!password.Any(char.IsDigit))
        {
            notification.AddError("La contraseña debe tener al menos un número.");
        }

        if(password.All(char.IsLetterOrDigit))
        {
            notification.AddError("La contraseña debe tener al menos un símbolo.");
        }
    }
}
