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
            throw new InvalidOperationException(
                $"Database migration failed on script '{result.ErrorScript?.Name}'.",
                result.Error);
        }
    }
}
