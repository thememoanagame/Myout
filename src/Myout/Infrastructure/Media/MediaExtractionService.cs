using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using Myout.Components.Pages;
using Myout.Media;

namespace Myout.Infrastructure.Media;

public sealed class MediaExtractionService(
    IYtDlpProcessAdapter processAdapter,
    IOptions<MediaEngineOptions> options,
    IWebHostEnvironment environment,
    ILogger<MediaExtractionService> logger) : IMediaExtractionService
{
    private static readonly Regex UrlPattern = new(
        """https?://[^\s"'<>]+""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    private static readonly Regex QueryValuePattern = new(
        """([?&][^=\s&]+=)[^&\s]+""",
        RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    public async Task<MediaExtractionResult> ExtractAudioAsync(
        string videoUrl,
        CancellationToken cancellationToken = default)
    {
        if (!YouTubeVideoUrlValidator.IsValid(videoUrl))
        {
            return MediaExtractionResult.Failed(MediaExtractionFailure.InvalidUrl);
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return MediaExtractionResult.Failed(MediaExtractionFailure.Cancelled);
        }

        string? workingDirectory = null;
        var keepOutput = false;

        try
        {
            var configuredTemporaryDirectory = options.Value.TemporaryDirectory;
            var temporaryRoot = string.IsNullOrWhiteSpace(configuredTemporaryDirectory)
                ? Path.Combine(Path.GetTempPath(), "myout-media")
                : Path.GetFullPath(configuredTemporaryDirectory);

            Directory.CreateDirectory(temporaryRoot);
            EnsureOutsideWebRoot(temporaryRoot);
            SetPrivateDirectoryPermissions(temporaryRoot);
            workingDirectory = Path.Combine(temporaryRoot, Guid.NewGuid().ToString("N"));
            EnsureOutsideWebRoot(workingDirectory);
            RejectSymlink(temporaryRoot);
            Directory.CreateDirectory(workingDirectory);
            SetPrivateDirectoryPermissions(workingDirectory);

            var outputPath = Path.Combine(workingDirectory, "audio.%(ext)s");
            ProcessRunResult processResult;

            try
            {
                processResult = await processAdapter.ExtractAudioAsync(
                    videoUrl,
                    outputPath,
                    cancellationToken);
            }
            catch (MediaExecutableNotFoundException exception)
            {
                logger.LogError(exception, "The configured yt-dlp executable could not be started.");
                return MediaExtractionResult.Failed(MediaExtractionFailure.ExecutableNotFound);
            }
            catch (MediaProcessExecutionException exception)
            {
                logger.LogError(exception, "The media process could not be executed.");
                return MediaExtractionResult.Failed(MediaExtractionFailure.ExtractionFailed);
            }
            catch (TimeoutException exception)
            {
                logger.LogWarning(exception, "The media extraction process timed out.");
                return MediaExtractionResult.Failed(MediaExtractionFailure.TimedOut);
            }
            catch (OperationCanceledException)
            {
                return MediaExtractionResult.Failed(MediaExtractionFailure.Cancelled);
            }

            if (processResult.ExitCode != 0)
            {
                logger.LogWarning(
                    "yt-dlp exited with code {ExitCode}. Diagnostic: {Diagnostic}",
                    processResult.ExitCode,
                    RedactDiagnostic(processResult.StandardError));
                return MediaExtractionResult.Failed(MediaExtractionFailure.ExtractionFailed);
            }

            var mp3Path = Path.Combine(workingDirectory, "audio.mp3");
            var audioFile = new FileInfo(mp3Path);
            if (!audioFile.Exists || audioFile.Length == 0)
            {
                logger.LogWarning("yt-dlp exited successfully without producing an MP3 file.");
                return MediaExtractionResult.Failed(MediaExtractionFailure.ExtractionFailed);
            }

            SetPrivateFilePermissions(mp3Path);
            RemoveIntermediateFiles(workingDirectory, mp3Path);
            keepOutput = true;
            return MediaExtractionResult.Success(mp3Path);
        }
        catch (IOException exception)
        {
            logger.LogError(exception, "Media extraction encountered a temporary storage error.");
            return MediaExtractionResult.Failed(MediaExtractionFailure.TemporaryStorageFailure);
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogError(exception, "Media extraction could not access temporary storage.");
            return MediaExtractionResult.Failed(MediaExtractionFailure.TemporaryStorageFailure);
        }
        finally
        {
            if (!keepOutput && workingDirectory is not null)
            {
                TryDeleteWorkingDirectory(workingDirectory);
            }
        }
    }

    private void EnsureOutsideWebRoot(string workingDirectory)
    {
        var webRoot = string.IsNullOrWhiteSpace(environment.WebRootPath)
            ? Path.Combine(environment.ContentRootPath, "wwwroot")
            : environment.WebRootPath;
        var webRootFullPath = ResolvePhysicalPath(webRoot).TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
        var workingFullPath = ResolvePhysicalPath(workingDirectory).TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);

        if (string.Equals(webRootFullPath, workingFullPath, StringComparison.OrdinalIgnoreCase)
            || workingFullPath.StartsWith(
                webRootFullPath + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase)
            || workingFullPath.StartsWith(
                webRootFullPath + Path.AltDirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException("Media temporary storage must be outside the web root.");
        }
    }

    private static string ResolvePhysicalPath(string path)
    {
        var fullPath = Path.GetFullPath(path);
        if (!OperatingSystem.IsLinux())
        {
            return fullPath;
        }

        var current = new DirectoryInfo(fullPath);
        if (!current.Exists)
        {
            return fullPath;
        }

        try
        {
            var resolved = current.ResolveLinkTarget(returnFinalTarget: true);
            return resolved?.FullName ?? fullPath;
        }
        catch (IOException)
        {
            return fullPath;
        }
        catch (UnauthorizedAccessException)
        {
            return fullPath;
        }
    }

    private static void RejectSymlink(string directoryPath)
    {
        var directory = new DirectoryInfo(directoryPath);
        if (directory.Exists && directory.LinkTarget is not null)
        {
            throw new IOException("Media temporary storage cannot use a symbolic link.");
        }
    }

    private static string RedactDiagnostic(string diagnostic)
    {
        var withoutUrls = UrlPattern.Replace(diagnostic, "[url]");
        return QueryValuePattern.Replace(withoutUrls, "$1[redacted]");
    }

    private static void RemoveIntermediateFiles(string workingDirectory, string mp3Path)
    {
        foreach (var filePath in Directory.EnumerateFiles(workingDirectory))
        {
            if (!string.Equals(filePath, mp3Path, StringComparison.Ordinal))
            {
                File.Delete(filePath);
            }
        }
    }

    private void TryDeleteWorkingDirectory(string workingDirectory)
    {
        try
        {
            if (Directory.Exists(workingDirectory))
            {
                Directory.Delete(workingDirectory, recursive: true);
            }
        }
        catch (IOException exception)
        {
            logger.LogError(exception, "Unable to clean a temporary media working directory.");
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogError(exception, "Unable to clean a temporary media working directory.");
        }
    }

    private static void SetPrivateDirectoryPermissions(string directoryPath)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(
                directoryPath,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    private static void SetPrivateFilePermissions(string filePath)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(filePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }
}
