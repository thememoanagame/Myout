using Microsoft.Extensions.Options;

namespace Myout.Infrastructure.ArtifactLifecycle;

public sealed class ArtifactCleanupService(
    ArtifactStore artifacts,
    IOptions<ArtifactStorageOptions> options,
    ILogger<ArtifactCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await artifacts.ReconcileAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Artifact startup reconciliation failed.");
        }

        using var timer = new PeriodicTimer(options.Value.CleanupInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await artifacts.CleanupExpiredAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Artifact cleanup encountered a storage error.");
            }
        }
    }
}
