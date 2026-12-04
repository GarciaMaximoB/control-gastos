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

// The compiled web app lives in wwwroot (copied there by the Dockerfile).
// In development there is no wwwroot: Vite serves the web and forwards /api here.
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();

// An unknown API route is a 404, never the web page.
app.MapFallback("/api/{**path}", () => Results.NotFound());

// Any other route belongs to the web app: its router decides what to show.
app.MapFallbackToFile("index.html");

app.Run();
