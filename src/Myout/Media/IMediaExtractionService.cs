namespace Myout.Media;

public interface IMediaExtractionService
{
    Task<MediaExtractionResult> ExtractAudioAsync(
        string videoUrl,
        CancellationToken cancellationToken = default);
}
