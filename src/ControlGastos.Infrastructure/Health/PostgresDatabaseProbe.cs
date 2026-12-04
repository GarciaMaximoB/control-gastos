using ControlGastos.Core.Health;
using Dapper;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ControlGastos.Infrastructure.Health;

public sealed class PostgresDatabaseProbe : IDatabaseProbe
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly ILogger<PostgresDatabaseProbe> _logger;

    public PostgresDatabaseProbe(NpgsqlDataSource dataSource, ILogger<PostgresDatabaseProbe> logger)
    {
        _dataSource = dataSource;
        _logger = logger;
    }

    public async Task<bool> CanConnectAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
            var command = new CommandDefinition("SELECT 1", cancellationToken: cancellationToken);
            return await connection.ExecuteScalarAsync<int>(command) == 1;
        }
        catch (NpgsqlException exception)
        {
            _logger.LogWarning(exception, "Database is not reachable");
            return false;
        }
    }
}
