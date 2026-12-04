using ControlGastos.Core.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace ControlGastos.IntegrationTests;

/// <summary>
/// Creating users and changing passwords with the real hasher and the real database.
/// The database is shared by the whole collection, so each test uses its own usernames.
/// </summary>
[Collection(nameof(ApiCollection))]
public sealed class UserAccountTests(ApiFixture fixture)
{
    private const string Password = "a long enough password";
    private const string OtherPassword = "another long enough password";

    [Fact]
    public async Task Creates_one_user_with_a_hash_of_the_password()
    {
        var username = NewUsername();
        await using var scope = fixture.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<UserAccountService>();

        var outcome = await service.SetPasswordAsync(username, Password, TestContext.Current.CancellationToken);

        Assert.Equal(SetPasswordOutcome.Created, outcome);
        var hashes = await GetPasswordHashesAsync(username);
        var hash = Assert.Single(hashes);
        Assert.NotEqual(Password, hash);
        Assert.Equal(PasswordCheck.Valid, Hasher(scope).Verify(hash, Password));
    }

    [Fact]
    public async Task Changes_the_password_of_an_existing_user_without_adding_another()
    {
        var username = NewUsername();
        await using var scope = fixture.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<UserAccountService>();
        await service.SetPasswordAsync(username, Password, TestContext.Current.CancellationToken);

        var outcome = await service.SetPasswordAsync(username, OtherPassword, TestContext.Current.CancellationToken);

        Assert.Equal(SetPasswordOutcome.PasswordChanged, outcome);
        var hash = Assert.Single(await GetPasswordHashesAsync(username));
        Assert.Equal(PasswordCheck.Valid, Hasher(scope).Verify(hash, OtherPassword));
        Assert.Equal(PasswordCheck.Failed, Hasher(scope).Verify(hash, Password));
    }

    [Fact]
    public async Task Reports_a_hash_made_with_fewer_iterations_as_outdated()
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        // The library default (100,000 iterations), below the one the project uses.
        var oldHash = new PasswordHasher<object>().HashPassword(new object(), Password);

        var check = Hasher(scope).Verify(oldHash, Password);

        Assert.Equal(PasswordCheck.ValidButOutdated, check);
    }

    [Fact]
    public async Task Stores_the_username_trimmed_and_lowercase()
    {
        var username = NewUsername();
        await using var scope = fixture.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<UserAccountService>();

        await service.SetPasswordAsync(
            $"  {username.ToUpperInvariant()}  ", Password, TestContext.Current.CancellationToken);

        Assert.Single(await GetPasswordHashesAsync(username));
    }

    private static string NewUsername() => $"maximo-{Guid.NewGuid():N}";

    private static IPasswordHasher Hasher(AsyncServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

    private async Task<List<string>> GetPasswordHashesAsync(string username)
    {
        await using var dataSource = NpgsqlDataSource.Create(fixture.ConnectionString);
        await using var command = dataSource.CreateCommand("SELECT password_hash FROM users WHERE username = $1");
        command.Parameters.Add(new NpgsqlParameter { Value = username });

        var hashes = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            hashes.Add(reader.GetString(0));
        }

        return hashes;
    }
}
