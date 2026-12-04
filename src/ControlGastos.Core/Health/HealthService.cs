namespace ControlGastos.Core.Health;

public sealed record HealthReport(bool DatabaseReachable)
{
    public bool IsHealthy => DatabaseReachable;
}

public sealed class HealthService
{
    private readonly IDatabaseProbe _databaseProbe;

    public HealthService(IDatabaseProbe databaseProbe)
    {
        _databaseProbe = databaseProbe;
    }

    public async Task<HealthReport> CheckAsync(CancellationToken cancellationToken)
    {
        var databaseReachable = await _databaseProbe.CanConnectAsync(cancellationToken);
        return new HealthReport(databaseReachable);
    }
}
