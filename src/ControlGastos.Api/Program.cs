using ControlGastos.Api.Commands;
using ControlGastos.Core.Health;
using ControlGastos.Core.Users;
using ControlGastos.Infrastructure;
using ControlGastos.Infrastructure.Migrations;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Composition root: the only place that decides which class implements each interface.
builder.Services.AddScoped<HealthService>();
builder.Services.AddScoped<UserAccountService>();
builder.Services.AddInfrastructure();

var app = builder.Build();

DatabaseMigrator.Migrate(app.Configuration.GetDatabaseConnectionString(), app.Logger);

// Console commands reuse the same configuration and services as the web app, then exit
// without starting the web server. Users are created here because there is no sign-up page.
if (args is ["create-user", ..])
{
    if (args is not ["create-user", var username])
    {
        Console.WriteLine("Uso: create-user <nombre>");
        return 2;
    }

    await using var scope = app.Services.CreateAsyncScope();
    var command = new CreateUserCommand(
        scope.ServiceProvider.GetRequiredService<UserAccountService>(),
        new ConsolePasswordPrompt(),
        Console.Out);

    // The host never starts here, so it has no shutdown token to offer; Ctrl+C ends the process.
    return await command.RunAsync(username, CancellationToken.None);
}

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
return 0;
