using Microsoft.Extensions.DependencyInjection;
using Myout.Media;

namespace Myout.Infrastructure.ArtifactLifecycle;

public sealed class ArtifactJobService(
    ArtifactStore artifacts,
    IServiceScopeFactory scopeFactory,
    ILogger<ArtifactJobService> logger) : IArtifactJobService
{
    public async Task<MediaJobSnapshot> SubmitAsync(
        string videoUrl,
        CancellationToken cancellationToken = default)
    {
        var job = await artifacts.CreateJobAsync(cancellationToken);
        _ = ProcessJobAsync(job.Id, videoUrl);
        return job;
    }

    public Task<MediaJobSnapshot?> GetAsync(string id, CancellationToken cancellationToken = default) =>
        artifacts.GetJobAsync(id, cancellationToken);

    private async Task ProcessJobAsync(string id, string videoUrl)
    {
        try
        {
            await artifacts.SetStateAsync(id, MediaJobState.Processing);
            await using var scope = scopeFactory.CreateAsyncScope();
            var extraction = scope.ServiceProvider.GetRequiredService<IMediaExtractionService>();
            var result = await extraction.ExtractAudioAsync(videoUrl);
            if (!result.IsSuccess || result.FilePath is null)
            {
                await artifacts.FailJobAsync(id, GetSafeFailureMessage(result.Failure));
                return;
            }

            await artifacts.CompleteJobAsync(id, result.FilePath);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Artifact job {JobId} failed.", id);
            try
            {
                await artifacts.FailJobAsync(id, "Audio processing failed. Check the link and try again.");
            }
            catch (Exception stateException)
            {
                logger.LogError(stateException, "Unable to record failure for artifact job {JobId}.", id);
            }
        }
    }

    private static string GetSafeFailureMessage(MediaExtractionFailure? failure) => failure switch
    {
        MediaExtractionFailure.InvalidUrl => "Enter a valid link to one YouTube video.",
        MediaExtractionFailure.Cancelled => "Audio processing was interrupted. Please try again.",
        MediaExtractionFailure.TimedOut => "Audio processing took too long. Please try again later.",
        MediaExtractionFailure.TemporaryStorageFailure => "Audio could not be saved right now. Please try again later.",
        _ => "Audio processing failed. Check that the video is available and try again."
    };
}
