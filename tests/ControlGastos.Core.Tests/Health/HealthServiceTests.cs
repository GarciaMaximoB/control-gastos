using ControlGastos.Core.Health;

namespace ControlGastos.Core.Tests.Health;

public class HealthServiceTests
{
    [Fact]
    public async Task Is_healthy_when_the_database_answers()
    {
        var service = new HealthService(new FakeDatabaseProbe(canConnect: true));

        var report = await service.CheckAsync(TestContext.Current.CancellationToken);

        Assert.True(report.IsHealthy);
        Assert.True(report.DatabaseReachable);
    }

    [Fact]
    public async Task Is_unhealthy_when_the_database_does_not_answer()
    {
        var service = new HealthService(new FakeDatabaseProbe(canConnect: false));

        var report = await service.CheckAsync(TestContext.Current.CancellationToken);

        Assert.False(report.IsHealthy);
        Assert.False(report.DatabaseReachable);
    }

    // Stands in for Postgres: the service only knows the interface, so any implementation works.
    private sealed class FakeDatabaseProbe(bool canConnect) : IDatabaseProbe
    {
        public Task<bool> CanConnectAsync(CancellationToken cancellationToken) => Task.FromResult(canConnect);
    }
}
