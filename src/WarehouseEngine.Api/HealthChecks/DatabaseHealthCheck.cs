using Microsoft.Extensions.Diagnostics.HealthChecks;
using WarehouseEngine.Infrastructure.DataContext;

namespace WarehouseEngine.Api.HealthChecks;

public sealed class DatabaseHealthCheck(WarehouseEngineContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
        return canConnect
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Database is unavailable.");
    }
}
