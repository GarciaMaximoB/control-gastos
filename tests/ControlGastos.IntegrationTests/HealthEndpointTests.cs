using System.Net;
using System.Net.Http.Json;
using ControlGastos.Api.Controllers;
using Npgsql;

namespace ControlGastos.IntegrationTests;

[Collection(nameof(ApiCollection))]
public sealed class HealthEndpointTests(ApiFixture fixture)
{
    [Fact]
    public async Task Returns_healthy_when_the_database_answers()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = fixture.CreateClient();

        var response = await client.GetAsync("/api/health", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>(cancellationToken);
        Assert.Equal(new HealthResponse("healthy", "reachable"), body);
    }

    [Fact]
    public async Task Applies_the_migrations_when_the_api_starts()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dataSource = NpgsqlDataSource.Create(fixture.ConnectionString);
        await using var command = dataSource.CreateCommand("SELECT to_regclass('users') IS NOT NULL");

        var usersTableExists = (bool?)await command.ExecuteScalarAsync(cancellationToken);

        Assert.True(usersTableExists);
    }
}
