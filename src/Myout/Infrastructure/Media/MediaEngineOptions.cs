namespace Myout.Infrastructure.Media;

public sealed class MediaEngineOptions
{
    public const string SectionName = "MediaEngine";

    public string YtDlpPath { get; set; } = "/usr/local/bin/yt-dlp";

    public string? FFmpegPath { get; set; }

    public string? DenoPath { get; set; }

    public string? TemporaryDirectory { get; set; }

    public int ProcessTimeoutSeconds { get; set; } = 1800;
}
