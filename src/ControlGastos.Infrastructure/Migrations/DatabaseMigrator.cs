using DbUp;
using Microsoft.Extensions.Logging;

namespace ControlGastos.Infrastructure.Migrations;

/// <summary>
/// Applies the embedded SQL scripts in Migrations/ that the database has not run yet.
/// Applied scripts are recorded in the "schemaversions" table by their full resource
/// name, so a migration must never be edited, renamed or moved once applied.
/// </summary>
public static class DatabaseMigrator
{
    public static void Migrate(string connectionString, ILogger logger)
    {
        var upgrader = DeployChanges.To
            .PostgresqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(typeof(DatabaseMigrator).Assembly)
            .WithTransactionPerScript()
            .LogTo(logger)
            .Build();

        var result = upgrader.PerformUpgrade();

        if (!result.Successful)
        {
            // No script means it failed before running any: usually the database is unreachable.
            var message = result.ErrorScript is null
                ? "Database migration failed before running any script. Is the database reachable?"
                : $"Database migration failed on script '{result.ErrorScript.Name}'.";

            throw new InvalidOperationException(message, result.Error);
        }
    }
}
