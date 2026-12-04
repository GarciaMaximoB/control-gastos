using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using ControlGastos.Api.Auth;
using ControlGastos.Api.Controllers;
using ControlGastos.Core.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;
using Npgsql;

namespace ControlGastos.IntegrationTests;

/// <summary>
/// Login, logout and the session cookie, through HTTP. The database is shared by the whole
/// collection, so each test creates its own user.
/// </summary>
[Collection(nameof(ApiCollection))]
public sealed class AuthEndpointsTests(ApiFixture fixture)
{
    private const string Password = "a long enough password";

    [Fact]
    public async Task Login_returns_the_user_and_sets_a_secure_session_cookie_for_30_days()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var username = await CreateUserAsync();
        using var client = fixture.CreateClient();

        var response = await LoginAsync(client, username, Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new SessionResponse(username), await response.Content.ReadFromJsonAsync<SessionResponse>(cancellationToken));
        var cookie = Assert.Single(GetSessionCookies(response));
        Assert.True(cookie.HttpOnly);
        Assert.True(cookie.Secure);
        Assert.Equal(Microsoft.Net.Http.Headers.SameSiteMode.Strict, cookie.SameSite);
        Assert.Equal("/", cookie.Path.Value);
        var expected = DateTimeOffset.UtcNow.AddDays(30);
        Assert.InRange(cookie.Expires!.Value, expected.AddMinutes(-1), expected.AddMinutes(1));
    }

    [Fact]
    public async Task The_session_token_identifies_the_user_by_id()
    {
        var username = await CreateUserAsync();
        using var client = fixture.CreateClient();

        var response = await LoginAsync(client, username, Password);

        var token = new JsonWebToken(Assert.Single(GetSessionCookies(response)).Value.Value);
        var user = await FindUserAsync(username);
        Assert.Equal(user.Id.ToString(), token.Subject);
        Assert.Equal(username, token.GetClaim("name").Value);
    }

    [Fact]
    public async Task Me_returns_the_logged_in_user()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var username = await CreateUserAsync();
        using var client = fixture.CreateClient();
        await LoginAsync(client, username, Password);

        var response = await client.GetAsync("/api/auth/me", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new SessionResponse(username), await response.Content.ReadFromJsonAsync<SessionResponse>(cancellationToken));
    }

    [Fact]
    public async Task Me_without_a_session_returns_401()
    {
        using var client = fixture.CreateClient();

        var response = await client.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_with_a_wrong_password_returns_401_without_a_cookie()
    {
        var username = await CreateUserAsync();
        using var client = fixture.CreateClient();

        var response = await LoginAsync(client, username, "a wrong but long password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.Contains(HeaderNames.SetCookie));
    }

    [Fact]
    public async Task Login_with_an_unknown_user_returns_401_without_a_cookie()
    {
        using var client = fixture.CreateClient();

        var response = await LoginAsync(client, NewUsername(), Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.Contains(HeaderNames.SetCookie));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"username":"maximo"}""")]
    [InlineData("""{"username":null,"password":"a long enough password"}""")]
    public async Task Login_without_a_username_or_password_returns_400(string body)
    {
        using var client = fixture.CreateClient();
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");

        var response = await client.PostAsync("/api/auth/login", content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_accepts_the_username_with_spaces_and_uppercase()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var username = await CreateUserAsync();
        using var client = fixture.CreateClient();

        var response = await LoginAsync(client, $"  {username.ToUpperInvariant()}  ", Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new SessionResponse(username), await response.Content.ReadFromJsonAsync<SessionResponse>(cancellationToken));
    }

    [Fact]
    public async Task Logout_removes_the_cookie_and_ends_the_session()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var username = await CreateUserAsync();
        using var client = fixture.CreateClient();
        await LoginAsync(client, username, Password);

        var response = await client.PostAsync("/api/auth/logout", content: null, cancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var cookie = Assert.Single(GetSessionCookies(response));
        Assert.True(cookie.Expires < DateTimeOffset.UtcNow);
        Assert.Equal("/", cookie.Path.Value);
        var me = await client.GetAsync("/api/auth/me", cancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Logout_works_with_an_invalid_session_cookie()
    {
        var response = await SendWithSessionCookieAsync(HttpMethod.Post, "/api/auth/logout", "not-a-token");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    // Checks that the hand-made tokens below are right, so the rejections that follow are
    // caused only by the key or the expiry.
    [Fact]
    public async Task Me_accepts_a_token_signed_with_the_api_key()
    {
        var token = CreateToken(ApiFixture.SigningKey, expires: DateTime.UtcNow.AddDays(1));

        var response = await SendWithSessionCookieAsync(HttpMethod.Get, "/api/auth/me", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Me_rejects_a_token_signed_with_another_key()
    {
        var otherKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var token = CreateToken(otherKey, expires: DateTime.UtcNow.AddDays(1));

        var response = await SendWithSessionCookieAsync(HttpMethod.Get, "/api/auth/me", token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_rejects_an_expired_token()
    {
        var token = CreateToken(ApiFixture.SigningKey, expires: DateTime.UtcNow.AddMinutes(-1));

        var response = await SendWithSessionCookieAsync(HttpMethod.Get, "/api/auth/me", token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_rejects_a_cookie_that_is_not_a_token()
    {
        var response = await SendWithSessionCookieAsync(HttpMethod.Get, "/api/auth/me", "not-a-token");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_replaces_a_hash_made_with_older_settings()
    {
        var username = await CreateUserAsync();
        // The library default (100,000 iterations), below the one the project uses.
        var oldHash = new PasswordHasher<object>().HashPassword(new object(), Password);
        await SetPasswordHashAsync(username, oldHash);
        using var client = fixture.CreateClient();

        var response = await LoginAsync(client, username, Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var newHash = (await FindUserAsync(username)).PasswordHash;
        Assert.NotEqual(oldHash, newHash);
        Assert.Equal(PasswordCheck.Valid, fixture.Services.GetRequiredService<IPasswordHasher>().Verify(newHash, Password));
    }

    private static string NewUsername() => $"maximo-{Guid.NewGuid():N}";

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string username, string password) =>
        client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(username, password), TestContext.Current.CancellationToken);

    private static IEnumerable<SetCookieHeaderValue> GetSessionCookies(HttpResponseMessage response) =>
        response.Headers.TryGetValues(HeaderNames.SetCookie, out var headers)
            ? SetCookieHeaderValue.ParseList(headers.ToList()).Where(cookie => cookie.Name == SessionCookie.Name)
            : [];

    // Sends the cookie by hand, as a browser would, without logging in first.
    private async Task<HttpResponseMessage> SendWithSessionCookieAsync(HttpMethod method, string path, string token)
    {
        using var client = fixture.CreateClient();
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Add(HeaderNames.Cookie, $"{SessionCookie.Name}={token}");

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static string CreateToken(string signingKey, DateTime expires) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = JwtSettings.Issuer,
            Audience = JwtSettings.Audience,
            IssuedAt = expires.AddDays(-30),
            NotBefore = expires.AddDays(-30),
            Expires = expires,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Name, "maximo"),
            ]),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Convert.FromBase64String(signingKey)), SecurityAlgorithms.HmacSha256),
        });

    private async Task<string> CreateUserAsync()
    {
        var username = NewUsername();
        await using var scope = fixture.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<UserAccountService>()
            .SetPasswordAsync(username, Password, TestContext.Current.CancellationToken);

        return username;
    }

    private async Task<UserCredentials> FindUserAsync(string username)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var user = await scope.ServiceProvider.GetRequiredService<IUserRepository>()
            .FindByUsernameAsync(username, TestContext.Current.CancellationToken);

        return Assert.IsType<UserCredentials>(user);
    }

    private async Task SetPasswordHashAsync(string username, string passwordHash)
    {
        await using var dataSource = NpgsqlDataSource.Create(fixture.ConnectionString);
        await using var command = dataSource.CreateCommand("UPDATE users SET password_hash = $1 WHERE username = $2");
        command.Parameters.Add(new NpgsqlParameter { Value = passwordHash });
        command.Parameters.Add(new NpgsqlParameter { Value = username });

        Assert.Equal(1, await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));
    }
}
