namespace CMMC.Application;

public interface IDatabaseConnectivity
{
    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
}
