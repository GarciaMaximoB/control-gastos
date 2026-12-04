using System.Net;
using System.Net.Http.Json;
using ControlGastos.Api.Controllers;

namespace ControlGastos.IntegrationTests;

[Collection(nameof(ApiCollection))]
public sealed class LoginRateLimitTests(ApiFixture fixture)
{
    [Fact]
    public async Task Rejects_the_sixth_login_attempt_in_a_minute_with_429()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        // Its own API instance, with its own counters, and without the high limit the shared
        // fixture sets: the production default of 5 attempts per minute applies.
        await using var factory = fixture.WithSettings(new() { ["Login:AttemptsPerMinute"] = null });
        using var client = ApiFixture.CreateClient(factory);
        var request = new LoginRequest($"maximo-{Guid.NewGuid():N}", "a wrong but long password");

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var allowed = await client.PostAsJsonAsync("/api/auth/login", request, cancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        var rejected = await client.PostAsJsonAsync("/api/auth/login", request, cancellationToken);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
    }

    [Fact]
    public async Task Does_not_limit_other_endpoints()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = fixture.WithSettings(new() { ["Login:AttemptsPerMinute"] = "1" });
        using var client = ApiFixture.CreateClient(factory);

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            var response = await client.GetAsync("/api/health", cancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
