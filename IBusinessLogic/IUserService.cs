using Domain.Entities;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IUserService
{
    (User? User, Notification Notification) RegisterUser(RegisterUserRequest request);

    IReadOnlyList<User> GetUsers(GetUsersQuery query);
}
