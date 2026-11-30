using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Myout.Infrastructure.Media;

public sealed class ProcessRunner : IProcessRunner
{
    private const int DiagnosticCharacterLimit = 8192;

    public async Task<ProcessRunResult> RunAsync(
        ProcessStartInfo startInfo,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (OperatingSystem.IsLinux()
            && startInfo.FileName is { Length: > 0 }
            && !File.Exists(startInfo.FileName))
        {
            throw new MediaExecutableNotFoundException(
                "The configured media executable was not found.");
        }

        using var process = new Process { StartInfo = startInfo };
        try
        {
            if (!process.Start())
            {
                throw new InvalidOperationException("The media process did not start.");
            }
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode is 2 or 3)
        {
            throw new MediaExecutableNotFoundException("The configured media executable was not found.", exception);
        }
        catch (FileNotFoundException exception)
        {
            throw new MediaExecutableNotFoundException("The configured media executable was not found.", exception);
        }
        catch (DirectoryNotFoundException exception)
        {
            throw new MediaExecutableNotFoundException("The configured media executable was not found.", exception);
        }
        catch (Win32Exception exception)
        {
            throw new MediaProcessExecutionException("The media process could not be started.", exception);
        }
        catch (InvalidOperationException exception)
        {
            throw new MediaProcessExecutionException("The media process could not be started.", exception);
        }

        var standardOutputTask = ReadBoundedAsync(process.StandardOutput);
        var standardErrorTask = ReadBoundedAsync(process.StandardError);
        using var timeoutSource = new CancellationTokenSource(timeout);
        using var linkedSource = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            timeoutSource.Token);

        try
        {
            await process.WaitForExitAsync(linkedSource.Token);
        }
        catch (OperationCanceledException)
        {
            Terminate(process);
            await process.WaitForExitAsync(CancellationToken.None);
            await Task.WhenAll(standardOutputTask, standardErrorTask);

            if (cancellationToken.IsCancellationRequested)
            {
                throw new OperationCanceledException(cancellationToken);
            }

            throw new TimeoutException("The media process exceeded its execution timeout.");
        }

        var (standardOutput, outputTruncated) = await standardOutputTask;
        var (standardError, errorTruncated) = await standardErrorTask;

        return new ProcessRunResult(
            process.ExitCode,
            standardOutput,
            standardError,
            outputTruncated || errorTruncated);
    }

    private static async Task<(string Output, bool Truncated)> ReadBoundedAsync(StreamReader reader)
    {
        var output = new StringBuilder(Math.Min(DiagnosticCharacterLimit, 1024));
        var buffer = new char[1024];
        var truncated = false;

        while (true)
        {
            var read = await reader.ReadAsync(buffer.AsMemory());
            if (read == 0)
            {
                return (output.ToString(), truncated);
            }

            var remaining = DiagnosticCharacterLimit - output.Length;
            if (remaining > 0)
            {
                output.Append(buffer, 0, Math.Min(read, remaining));
            }

            truncated |= read > remaining;
        }
    }

    private static void Terminate(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
            // The process exited between the state check and the kill request.
        }
        catch (Win32Exception)
        {
            // The process may have exited while the cancellation was being delivered.
        }
    }
}
