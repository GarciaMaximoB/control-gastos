using System.Threading.RateLimiting;
using ControlGastos.Api.Auth;
using ControlGastos.Api.Commands;
using ControlGastos.Api.Controllers;
using ControlGastos.Core.Health;
using ControlGastos.Core.Users;
using ControlGastos.Infrastructure;
using ControlGastos.Infrastructure.Migrations;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Composition root: the only place that decides which class implements each interface.
builder.Services.AddScoped<HealthService>();
builder.Services.AddScoped<UserAccountService>();
builder.Services.AddScoped<LoginService>();
builder.Services.AddInfrastructure();

// Sessions: login signs a JWT and stores it in a cookie; the browser sends it back on every request.
// The settings are created when first needed, not here, so the create-user command runs without
// a signing key and tests can change the configuration before that happens.
builder.Services.AddSingleton(provider =>
    JwtSettings.FromConfiguration(provider.GetRequiredService<IConfiguration>()));
builder.Services.AddSingleton<SessionTokenIssuer>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<JwtSettings>((options, jwtSettings) =>
    {
        options.TokenValidationParameters = jwtSettings.CreateValidationParameters();

        // Keeps claim names as they are in the token ("sub", "name") instead of renaming them.
        options.MapInboundClaims = false;

        // JwtBearer looks for the token in the Authorization header; this app keeps it in a cookie.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                context.Token = context.Request.Cookies[SessionCookie.Name];
                return Task.CompletedTask;
            },
        };
    });

// Every endpoint requires a logged-in user unless it is marked [AllowAnonymous]:
// a new endpoint that forgets the attribute stays closed instead of exposing data.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// Limits login attempts per client address, so passwords cannot be guessed by trying many in a row.
// The counters live in memory: restarting the API resets them.
builder.Services.AddRateLimiter(options => options.RejectionStatusCode = StatusCodes.Status429TooManyRequests);
builder.Services.AddOptions<RateLimiterOptions>()
    .Configure<IConfiguration>((options, configuration) =>
    {
        // Configurable only so integration tests, which log in many times from one address, are not blocked.
        var attemptsPerMinute = configuration.GetValue("Login:AttemptsPerMinute", 5);

        options.AddPolicy(AuthController.LoginRateLimitPolicy, httpContext => RateLimitPartition.GetFixedWindowLimiter(
            // Behind a reverse proxy every request comes from the proxy's address and all clients
            // would share one limit: the real address has to be forwarded before deploying that way.
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = attemptsPerMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
    });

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

// Checked here, after the create-user branch, because that command never signs tokens.
// Creating the settings now stops the web app at startup if the key is missing or too short,
// instead of failing on the first login.
app.Services.GetRequiredService<JwtSettings>();

// The compiled web app lives in wwwroot (copied there by the Dockerfile).
// In development there is no wwwroot: Vite serves the web and forwards /api here.
// Static files come before authorization, so the web's files load without a session.
app.UseDefaultFiles();
app.UseStaticFiles();

// Routing first, so the middleware after it knows which endpoint was matched and can read
// its attributes ([EnableRateLimiting], [AllowAnonymous]). The rate limiter runs before
// authentication: a rejected login attempt costs as little as possible.
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// An unknown API route is a 404, never the web page. Anonymous, so it is a 404 and not a 401.
app.MapFallback("/api/{**path}", () => Results.NotFound()).AllowAnonymous();

// Any other route belongs to the web app: its router decides what to show.
// The page must load without a session, since it is where the user logs in.
app.MapFallbackToFile("index.html").AllowAnonymous();

app.Run();
return 0;
