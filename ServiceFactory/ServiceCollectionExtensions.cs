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
    public static IServiceCollection AddFarmeOrtServices(this IServiceCollection services, string connectionString,
        string jwtSigningKey)
    {
        services.AddDbContext<FarmeOrtDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITournamentRepository, TournamentRepository>();
        services.AddScoped<ISkillRepository, SkillRepository>();
        services.AddScoped<IPlayerSkillRepository, PlayerSkillRepository>();
        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
        services.AddScoped<ITransactionRunner, TransactionRunner>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenGenerator>(new JwtTokenGenerator(jwtSigningKey));
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITournamentService, TournamentService>();
        services.AddScoped<ISkillService, SkillService>();
        services.AddScoped<IPlayerSkillService, PlayerSkillService>();
        services.AddScoped<IRequiredSkillService, RequiredSkillService>();
        services.AddScoped<IEnrollmentService, EnrollmentService>();

        return services;
    }
}
