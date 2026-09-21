using BusinessLogic;
using DataAccess;
using DataAccess.Repositories;
using DataAccess.Security;
using IBusinessLogic;
using IDataAccess;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ServiceFactory;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFarmeOrtServices(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<FarmeOrtDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IUserService, UserService>();

        return services;
    }
}
