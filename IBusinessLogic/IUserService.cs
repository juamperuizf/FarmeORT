using Domain.Entities;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IUserService
{
    (User? User, Notification Notification) RegisterUser(RegisterUserRequest request);

    (User? User, Notification Notification) CreateUser(CreateUserRequest request);

    IReadOnlyList<User> GetUsers(GetUsersQuery query);

    (User? User, Notification Notification) GetUser(Guid id);
}
