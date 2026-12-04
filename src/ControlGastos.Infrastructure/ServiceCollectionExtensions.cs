using ControlGastos.Core.Health;
using ControlGastos.Core.Users;
using ControlGastos.Infrastructure.Health;
using ControlGastos.Infrastructure.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace ControlGastos.Infrastructure;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Infrastructure implementations of the Core interfaces.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // One data source for the whole app: it owns the connection pool.
        // Created through a factory so the container disposes it on shutdown, and so the
        // connection string is read when first needed (tests can override it before that).
        services.AddSingleton(provider =>
            NpgsqlDataSource.Create(provider.GetRequiredService<IConfiguration>().GetDatabaseConnectionString()));

        services.AddScoped<IDatabaseProbe, PostgresDatabaseProbe>();

        // The hasher keeps no state between calls, so one instance serves everyone.
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddScoped<IUserRepository, PostgresUserRepository>();

        return services;
    }

    public static string GetDatabaseConnectionString(this IConfiguration configuration) =>
        configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException(
            "Connection string 'Default' is not configured. Set it with dotnet user-secrets (see README).");
}
