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
    private ApiFactory? _factory;

    public string ConnectionString => _database.GetConnectionString();

    public HttpClient CreateClient() =>
        (_factory ?? throw new InvalidOperationException("The fixture has not been initialized.")).CreateClient();

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync(TestContext.Current.CancellationToken);

        _factory = new ApiFactory(ConnectionString);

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
    }

    private sealed class ApiFactory(string connectionString) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // Not Development: user secrets (the local database password) are not loaded.
            builder.UseEnvironment("Testing");

            builder.ConfigureAppConfiguration(configuration =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = connectionString,
                }));
        }
    }
}

[CollectionDefinition(nameof(ApiCollection))]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
}
