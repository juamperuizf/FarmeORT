using ServiceFactory;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("FarmeOrt")
                       ?? throw new InvalidOperationException("Connection string 'FarmeOrt' is not configured.");

builder.Services.AddControllers();
builder.Services.AddFarmeOrtServices(connectionString);

var app = builder.Build();

app.MapControllers();

app.Run();
