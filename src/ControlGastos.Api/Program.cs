using ControlGastos.Infrastructure.Migrations;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

var app = builder.Build();

var connectionString = app.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "Connection string 'Default' is not configured. Set it with dotnet user-secrets (see README).");

DatabaseMigrator.Migrate(connectionString, app.Logger);

app.MapControllers();

app.Run();
