using Npgsql;

namespace ControlGastos.IntegrationTests;

/// <summary>
/// Rules the database itself enforces on users, whatever the application does.
/// The database is shared by the whole collection, so each test uses its own usernames.
/// </summary>
[Collection(nameof(ApiCollection))]
public sealed class UsersTableTests(ApiFixture fixture)
{
    [Fact]
    public async Task Accepts_a_lowercase_username()
    {
        var username = NewUsername();

        await InsertUserAsync(username);

        Assert.Equal(1, await CountUsersAsync(username));
    }

    [Fact]
    public async Task Rejects_a_repeated_username()
    {
        var username = NewUsername();
        await InsertUserAsync(username);

        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertUserAsync(username));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
        Assert.Equal("users_username_key", error.ConstraintName);
    }

    [Fact]
    public async Task Rejects_a_username_with_uppercase_letters()
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertUserAsync("Maximo" + NewUsername()));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
        Assert.Equal("users_username_lowercase", error.ConstraintName);
    }

    [Fact]
    public async Task Rejects_an_empty_username()
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertUserAsync(""));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
        Assert.Equal("users_username_not_empty", error.ConstraintName);
    }

    private static string NewUsername() => $"user-{Guid.NewGuid():N}";

    private async Task InsertUserAsync(string username)
    {
        await using var dataSource = NpgsqlDataSource.Create(fixture.ConnectionString);
        await using var command = dataSource.CreateCommand(
            "INSERT INTO users (username, password_hash) VALUES ($1, 'not-a-real-hash')");
        command.Parameters.Add(new NpgsqlParameter { Value = username });

        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private async Task<long> CountUsersAsync(string username)
    {
        await using var dataSource = NpgsqlDataSource.Create(fixture.ConnectionString);
        await using var command = dataSource.CreateCommand("SELECT count(*) FROM users WHERE username = $1");
        command.Parameters.Add(new NpgsqlParameter { Value = username });

        return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }
}
