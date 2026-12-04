using ControlGastos.Core.Health;
using ControlGastos.Infrastructure;
using ControlGastos.Infrastructure.Migrations;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Composition root: the only place that decides which class implements each interface.
builder.Services.AddScoped<HealthService>();
builder.Services.AddInfrastructure();

var app = builder.Build();

DatabaseMigrator.Migrate(app.Configuration.GetDatabaseConnectionString(), app.Logger);

app.MapControllers();

app.Run();
