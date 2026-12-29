using CMMC.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CMMC.Infrastructure.SqlServer;

internal sealed partial class SqlServerConnectivity(
    CmmcDbContext context,
    ILogger<SqlServerConnectivity> logger) : IDatabaseConnectivity
{
    public async Task<bool> CanConnectAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(context.Database.GetConnectionString()))
        {
            LogUnconfigured(logger);
            return false;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var postgres = context.Database.IsNpgsql();
        timeout.CancelAfter(TimeSpan.FromSeconds(postgres ? 12 : 4));

        try
        {
            var connected = await context.Database.CanConnectAsync(timeout.Token);
            if (!connected && postgres)
            {
                await Task.Delay(400, timeout.Token);
                connected = await context.Database.CanConnectAsync(timeout.Token);
            }
            if (connected && postgres)
                connected = !(await context.Database.GetPendingMigrationsAsync(timeout.Token)).Any();
            cancellationToken.ThrowIfCancellationRequested();
            if (!connected)
            {
                LogUnavailable(logger);
            }

            return connected;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            LogUnavailable(logger);
            return false;
        }
    }

    [LoggerMessage(EventId = 1001, Level = LogLevel.Debug, Message = "The CMMC database connection is not configured.")]
    private static partial void LogUnconfigured(ILogger logger);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Warning, Message = "The CMMC database connectivity check failed.")]
    private static partial void LogUnavailable(ILogger logger);
}
