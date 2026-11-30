namespace Myout.Infrastructure.ArtifactLifecycle;

public interface IArtifactJobService
{
    Task<MediaJobSnapshot> SubmitAsync(string videoUrl, CancellationToken cancellationToken = default);

    Task<MediaJobSnapshot?> GetAsync(string id, CancellationToken cancellationToken = default);
}
