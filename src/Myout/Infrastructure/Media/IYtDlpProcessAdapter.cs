namespace Myout.Infrastructure.Media;

public interface IYtDlpProcessAdapter
{
    Task<ProcessRunResult> ExtractAudioAsync(
        string videoUrl,
        string outputPath,
        CancellationToken cancellationToken);
}
