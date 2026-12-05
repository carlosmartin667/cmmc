using CMMC.Domain;

namespace CMMC.Application;

public sealed class SystemStatusService(IDatabaseConnectivity database)
{
    public async Task<SystemAvailability> CheckAsync(CancellationToken cancellationToken)
    {
        var connected = await database.CanConnectAsync(cancellationToken);
        return new SystemAvailability(
            Availability.Available,
            connected ? Availability.Available : Availability.Unavailable);
    }
}
