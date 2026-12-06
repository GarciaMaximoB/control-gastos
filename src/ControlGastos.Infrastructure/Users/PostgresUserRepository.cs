using ControlGastos.Core.Users;
using Dapper;
using Npgsql;

namespace ControlGastos.Infrastructure.Users;

public sealed class PostgresUserRepository : IUserRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public PostgresUserRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<bool> ChangePasswordHashAsync(
        string username, string passwordHash, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        var command = new CommandDefinition(
            "UPDATE users SET password_hash = @PasswordHash WHERE username = @Username",
            new { Username = username, PasswordHash = passwordHash },
            cancellationToken: cancellationToken);

        // The number of updated rows tells whether the user existed.
        return await connection.ExecuteAsync(command) > 0;
    }

    public async Task AddAsync(string username, string passwordHash, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        var command = new CommandDefinition(
            "INSERT INTO users (username, password_hash) VALUES (@Username, @PasswordHash)",
            new { Username = username, PasswordHash = passwordHash },
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(command);
    }

    public async Task<UserCredentials?> FindByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        // Dapper fills the record by matching column names to its constructor parameters.
        // The aliases are quoted because Postgres lowercases unquoted names.
        var command = new CommandDefinition(
            """
            SELECT id AS "Id", username AS "Username", password_hash AS "PasswordHash"
            FROM users
            WHERE username = @Username
            """,
            new { Username = username },
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<UserCredentials>(command);
    }
}
