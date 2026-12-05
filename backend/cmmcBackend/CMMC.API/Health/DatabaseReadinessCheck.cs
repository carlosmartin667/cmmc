using CMMC.Application;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CMMC.API.Health;

internal sealed class DatabaseReadinessCheck(IDatabaseConnectivity database) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        return await database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy();
    }
}
