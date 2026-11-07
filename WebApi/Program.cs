using ServiceFactory;
using WebApi;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("FarmeOrt")
                       ?? throw new InvalidOperationException("Connection string 'FarmeOrt' is not configured.");

var jwtSigningKey = builder.Configuration["Jwt:Key"]
                    ?? throw new InvalidOperationException("Jwt:Key is not configured.");

builder.Services.AddFarmeOrtControllers();
builder.Services.AddFarmeOrtCors(builder.Configuration);
builder.Services.AddFarmeOrtAuthorization(jwtSigningKey);
builder.Services.AddFarmeOrtServices(connectionString, jwtSigningKey, builder.Configuration["Plugins:Directory"]);

var app = builder.Build();

app.UseCors();

app.MapControllers();

app.Run();
