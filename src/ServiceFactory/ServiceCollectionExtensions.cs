using BusinessLogic;
using DataAccess;
using DataAccess.Randomization;
using DataAccess.Repositories;
using DataAccess.Security;
using Domain.Battles;
using Domain.Elo;
using Domain.Matchmaking;
using IBusinessLogic;
using IDataAccess;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PluginLoader;

namespace ServiceFactory;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFarmeOrtServices(this IServiceCollection services, string connectionString,
        string jwtSigningKey, string? pluginsDirectory = null)
    {
        var importersDirectory = pluginsDirectory ?? Path.Combine(AppContext.BaseDirectory, "Plugins");
        services.AddDbContext<FarmeOrtDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITournamentRepository, TournamentRepository>();
        services.AddScoped<ISkillRepository, SkillRepository>();
        services.AddScoped<IPlayerSkillRepository, PlayerSkillRepository>();
        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
        services.AddScoped<IBattleRepository, BattleRepository>();
        services.AddScoped<IEloRuleRepository, EloRuleRepository>();
        services.AddScoped<IRankingRepository, RankingRepository>();
        services.AddScoped<IAuditRepository, AuditRepository>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenGenerator>(new JwtTokenGenerator(jwtSigningKey));
        services.AddSingleton<IMatchmakingStrategy, EloDescendingPairing>();
        services.AddSingleton<IEloCalculator, StandardEloCalculator>();
        services.AddSingleton<IRandomPlayerSelector>(new RandomPlayerSelector(Random.Shared));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IAuditTrail, AuditTrail>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITournamentService, TournamentService>();
        services.AddScoped<ISkillService, SkillService>();
        services.AddScoped<IPlayerSkillService, PlayerSkillService>();
        services.AddScoped<IRequiredSkillService, RequiredSkillService>();
        services.AddScoped<IEnrollmentService, EnrollmentService>();
        services.AddScoped<IRoundService, RoundService>();
        services.AddScoped<IBattleService, BattleService>();
        services.AddScoped<IEloRuleService, EloRuleService>();
        services.AddScoped<IRankingService, RankingService>();
        services.AddSingleton<IImporterCatalog>(new ReflectionImporterCatalog(importersDirectory));
        services.AddScoped<ISkillImportService, SkillImportService>();

        return services;
    }
}
