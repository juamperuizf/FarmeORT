using DataAccess;
using DataAccess.Repositories;
using IDataAccess;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ServiceFactory;
using WebApi;
using WebApi.Controllers;

namespace TestAPI;

internal static class SqlServerTestApplication
{
    public static WebApplication Create(SqlServerTestDatabase database, EnrollmentReadBarrier? barrier = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(EnrollmentsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(TestJwt.SigningKey);
        builder.Services.AddFarmeOrtServices(database.ConnectionString, TestJwt.SigningKey);
        if(barrier is not null)
        {
            builder.Services.AddScoped<IEnrollmentRepository>(services => new CoordinatedEnrollmentRepository(
                new EnrollmentRepository(services.GetRequiredService<FarmeOrtDbContext>()), barrier));
        }

        var app = builder.Build();
        app.MapControllers();
        return app;
    }
}
