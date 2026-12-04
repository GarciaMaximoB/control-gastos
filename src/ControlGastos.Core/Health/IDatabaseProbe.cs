namespace ControlGastos.Core.Health;

/// <summary>
/// Checks whether the database answers. Core only knows this contract;
/// Infrastructure provides the implementation that talks to Postgres.
/// </summary>
public interface IDatabaseProbe
{
    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
}
