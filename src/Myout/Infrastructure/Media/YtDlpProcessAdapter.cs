using System.Diagnostics;
using Microsoft.Extensions.Options;

namespace Myout.Infrastructure.Media;

public sealed class YtDlpProcessAdapter(
    IProcessRunner processRunner,
    IOptions<MediaEngineOptions> options) : IYtDlpProcessAdapter
{
    public Task<ProcessRunResult> ExtractAudioAsync(
        string videoUrl,
        string outputPath,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var configuredFfmpegPath = settings.FFmpegPath;
        var ffmpegPath = string.IsNullOrWhiteSpace(configuredFfmpegPath)
            ? ResolveFfmpegPath()
            : configuredFfmpegPath;

        var startInfo = new ProcessStartInfo
        {
            FileName = ResolveYtDlpPath(settings.YtDlpPath),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        startInfo.ArgumentList.Add("--ignore-config");
        startInfo.ArgumentList.Add("--no-playlist");
        startInfo.ArgumentList.Add("--format");
        startInfo.ArgumentList.Add("worstvideo+bestaudio");
        startInfo.ArgumentList.Add("--extract-audio");
        startInfo.ArgumentList.Add("--audio-format");
        startInfo.ArgumentList.Add("mp3");
        startInfo.ArgumentList.Add("--audio-quality");
        startInfo.ArgumentList.Add("0");
        startInfo.ArgumentList.Add("--ffmpeg-location");
        startInfo.ArgumentList.Add(ffmpegPath);
        startInfo.ArgumentList.Add("--output");
        startInfo.ArgumentList.Add(outputPath);
        startInfo.ArgumentList.Add("--no-progress");

        if (!string.IsNullOrWhiteSpace(settings.DenoPath)
            && File.Exists(settings.DenoPath))
        {
            startInfo.ArgumentList.Add("--js-runtimes");
            startInfo.ArgumentList.Add($"deno:{settings.DenoPath}");
        }

        startInfo.ArgumentList.Add(videoUrl);

        return processRunner.RunAsync(
            startInfo,
            TimeSpan.FromSeconds(settings.ProcessTimeoutSeconds),
            cancellationToken);
    }

    private static string ResolveYtDlpPath(string configuredPath)
    {
        if (Path.IsPathFullyQualified(configuredPath))
        {
            return configuredPath;
        }

        var appRelativePath = Path.Combine(AppContext.BaseDirectory, configuredPath);
        return File.Exists(appRelativePath) ? appRelativePath : configuredPath;
    }

    private static string ResolveFfmpegPath()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "ffmpeg"),
            Path.Combine(AppContext.BaseDirectory, "runtimes", "linux-x64", "native", "ffmpeg"),
            "/usr/bin/ffmpeg"
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return candidates[0];
    }
}
