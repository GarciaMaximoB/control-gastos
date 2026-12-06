using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Testcontainers.PostgreSql;

namespace ControlGastos.IntegrationTests;

/// <summary>
/// Shared by every test in the collection: one fresh Postgres container per test run,
/// and the API running in memory against it.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    // Same image as compose.yaml.
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18").Build();
    private readonly DirectoryInfo _webRoot = Directory.CreateTempSubdirectory("control-gastos-web-");
    private ApiFactory? _factory;

    /// <summary>Marker inside the fake index.html, to tell the web page apart from other responses.</summary>
    public const string WebPageMarker = "control-gastos-test-web-page";

    /// <summary>The key the API signs session tokens with, new on every test run.</summary>
    public static readonly string SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    public string ConnectionString => _database.GetConnectionString();

    public HttpClient CreateClient() => CreateClient(Factory);

    /// <summary>The API's service container, to use its classes without going through HTTP.</summary>
    public IServiceProvider Services => Factory.Services;

    /// <summary>
    /// A separate instance of the API with some settings changed, for tests that need a different
    /// configuration. It shares the database; the caller disposes it.
    /// </summary>
    public WebApplicationFactory<Program> WithSettings(Dictionary<string, string?> settings) =>
        Factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(settings)));

    // The session cookie is Secure, and HttpClient only sends Secure cookies to https addresses.
    public static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private ApiFactory Factory =>
        _factory ?? throw new InvalidOperationException("The fixture has not been initialized.");

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync(TestContext.Current.CancellationToken);

        // Stands in for the compiled web app that the Dockerfile copies into wwwroot.
        await File.WriteAllTextAsync(
            Path.Combine(_webRoot.FullName, "index.html"),
            $"<!doctype html><title>{WebPageMarker}</title>",
            TestContext.Current.CancellationToken);

        _factory = new ApiFactory(ConnectionString, _webRoot.FullName);

        // Creating the first client starts the API, which applies the migrations.
        using var _ = _factory.CreateClient();
    }

    public async ValueTask DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        await _database.DisposeAsync();
        _webRoot.Delete(recursive: true);
    }

    private sealed class ApiFactory(string connectionString, string webRoot) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // Not Development: user secrets (the local database password) are not loaded.
            builder.UseEnvironment("Testing");
            builder.UseWebRoot(webRoot);

            builder.ConfigureAppConfiguration(configuration =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = connectionString,
                    ["Jwt:SigningKey"] = SigningKey,

                    // Every test logs in from the same address and shares one API, so the real
                    // limit (5 per minute) would block them. LoginRateLimitTests checks the limit
                    // on its own API instance.
                    ["Login:AttemptsPerMinute"] = "1000",
                }));
        }
    }
}

[CollectionDefinition(nameof(ApiCollection))]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
}
