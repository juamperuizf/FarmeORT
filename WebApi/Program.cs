using ServiceFactory;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("FarmeOrt")
                       ?? throw new InvalidOperationException("Connection string 'FarmeOrt' is not configured.");

var jwtSigningKey = builder.Configuration["Jwt:Key"]
                    ?? throw new InvalidOperationException("Jwt:Key is not configured.");

builder.Services.AddControllers();
builder.Services.AddFarmeOrtServices(connectionString, jwtSigningKey);

var app = builder.Build();

app.MapControllers();

app.Run();
