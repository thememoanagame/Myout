using System.Diagnostics;

namespace Myout.Infrastructure.Media;

public interface IProcessRunner
{
    Task<ProcessRunResult> RunAsync(
        ProcessStartInfo startInfo,
        TimeSpan timeout,
        CancellationToken cancellationToken);
}
