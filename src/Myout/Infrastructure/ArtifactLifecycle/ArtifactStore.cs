using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace Myout.Infrastructure.ArtifactLifecycle;

public sealed class ArtifactStore
{
    private static readonly Regex IdPattern = new("^[A-Za-z0-9_-]{43}$", RegexOptions.CultureInvariant);
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly Dictionary<string, ArtifactRecord> records = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> activeDownloads = new(StringComparer.Ordinal);
    private readonly string root;
    private readonly TimeSpan retention;
    private readonly ILogger<ArtifactStore> logger;

    public ArtifactStore(IOptions<ArtifactStorageOptions> options, ILogger<ArtifactStore> logger)
    {
        root = Path.GetFullPath(options.Value.Directory);
        retention = options.Value.Retention;
        this.logger = logger;
        Directory.CreateDirectory(root);
        RejectSymlink(root);
        SetPrivateDirectoryPermissions(root);
    }

    public async Task<MediaJobSnapshot> CreateJobAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var id = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32))
                .TrimEnd('=').Replace('+', '-').Replace('/', '_');
            var created = DateTimeOffset.UtcNow;
            var record = new ArtifactRecord(id, MediaJobState.Pending, created, created + retention);
            records.Add(id, record);
            await SaveRecordAsync(record, cancellationToken);
            return ToSnapshot(record);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<MediaJobSnapshot?> GetJobAsync(string id, CancellationToken cancellationToken = default)
    {
        if (!IsValidId(id))
        {
            return null;
        }

        await gate.WaitAsync(cancellationToken);
        try
        {
            if (!records.TryGetValue(id, out var record))
            {
                return null;
            }

            return ToSnapshot(record.ExpiresAtUtc <= DateTimeOffset.UtcNow
                ? record with { State = MediaJobState.Expired }
                : record);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task SetStateAsync(string id, MediaJobState state)
    {
        await gate.WaitAsync();
        try
        {
            if (!records.TryGetValue(id, out var record) || record.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            {
                return;
            }

            record = record with { State = state, FailureMessage = null };
            records[id] = record;
            await SaveRecordAsync(record, CancellationToken.None);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task FailJobAsync(string id, string safeMessage)
    {
        await gate.WaitAsync();
        try
        {
            if (!records.TryGetValue(id, out var record) || record.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            {
                return;
            }

            record = record with { State = MediaJobState.Failed, FailureMessage = safeMessage };
            records[id] = record;
            await SaveRecordAsync(record, CancellationToken.None);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task CompleteJobAsync(string id, string extractedPath)
    {
        await gate.WaitAsync();
        try
        {
            if (!records.TryGetValue(id, out var record) || record.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            {
                DeleteExtractionOutput(extractedPath);
                return;
            }

            var source = Path.GetFullPath(extractedPath);
            EnsureUnderRoot(source);
            RejectSymlink(source);
            RejectSymlink(Path.GetDirectoryName(source)!);
            if (!File.Exists(source) || !string.Equals(Path.GetFileName(source), "audio.mp3", StringComparison.Ordinal))
            {
                throw new IOException("The extraction output was not a generated MP3 artifact.");
            }

            var artifactDirectory = ArtifactDirectory(id);
            Directory.CreateDirectory(artifactDirectory);
            RejectSymlink(artifactDirectory);
            SetPrivateDirectoryPermissions(artifactDirectory);
            var destination = ArtifactFile(id);
            File.Move(source, destination, overwrite: false);
            SetPrivateFilePermissions(destination);
            DeleteExtractionOutput(extractedPath);

            record = record with { State = MediaJobState.Completed, FailureMessage = null };
            records[id] = record;
            await SaveRecordAsync(record, CancellationToken.None);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<ArtifactDownloadResult> OpenDownloadAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidId(id))
        {
            return new ArtifactDownloadResult(ArtifactDownloadStatus.Missing);
        }

        await gate.WaitAsync(cancellationToken);
        try
        {
            if (!records.TryGetValue(id, out var record))
            {
                return new ArtifactDownloadResult(ArtifactDownloadStatus.Missing);
            }

            if (record.ExpiresAtUtc <= DateTimeOffset.UtcNow || record.State == MediaJobState.Expired)
            {
                return new ArtifactDownloadResult(ArtifactDownloadStatus.Expired);
            }

            if (record.State != MediaJobState.Completed)
            {
                return new ArtifactDownloadResult(ArtifactDownloadStatus.Missing);
            }

            var path = ArtifactFile(id);
            RejectSymlink(ArtifactDirectory(id));
            RejectSymlink(path);
            if (!File.Exists(path))
            {
                return new ArtifactDownloadResult(ArtifactDownloadStatus.Missing);
            }

            var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            activeDownloads[id] = activeDownloads.GetValueOrDefault(id) + 1;
            return new ArtifactDownloadResult(
                ArtifactDownloadStatus.Found,
                new DownloadLeaseStream(stream, () => ReleaseDownloadAsync(id)),
                $"myout-{id}.mp3");
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task ReconcileAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            records.Clear();
            var keepDirectories = new HashSet<string>(StringComparer.Ordinal);
            foreach (var metadataPath in Directory.EnumerateFiles(root, "*.json", SearchOption.TopDirectoryOnly))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var id = Path.GetFileNameWithoutExtension(metadataPath);
                if (!IsValidId(id) || IsSymlink(metadataPath))
                {
                    DeleteFileOrLink(metadataPath);
                    continue;
                }

                try
                {
                    await using var metadataStream = File.OpenRead(metadataPath);
                    var record = await JsonSerializer.DeserializeAsync<ArtifactRecord>(
                        metadataStream, cancellationToken: cancellationToken);
                    if (record is null || record.Id != id || record.State != MediaJobState.Completed
                        || record.ExpiresAtUtc <= DateTimeOffset.UtcNow)
                    {
                        DeleteRecordFiles(id, metadataPath);
                        continue;
                    }

                    var artifactDirectory = ArtifactDirectory(id);
                    var artifactFile = ArtifactFile(id);
                    RejectSymlink(artifactDirectory);
                    RejectSymlink(artifactFile);
                    if (!File.Exists(artifactFile))
                    {
                        DeleteRecordFiles(id, metadataPath);
                        continue;
                    }

                    SetPrivateFilePermissions(metadataPath);
                    SetPrivateFilePermissions(artifactFile);
                    records[id] = record;
                    keepDirectories.Add(Path.GetFileName(artifactDirectory));
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
                {
                    logger.LogWarning("Removing unreadable artifact metadata {MetadataName}.", Path.GetFileName(metadataPath));
                    DeleteRecordFiles(id, metadataPath);
                }
            }

            foreach (var entry in Directory.EnumerateFileSystemEntries(root, "*", SearchOption.TopDirectoryOnly))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var name = Path.GetFileName(entry);
                if (Directory.Exists(entry) || IsSymlink(entry))
                {
                    if (!keepDirectories.Contains(name))
                    {
                        DeleteDirectoryOrLink(entry);
                    }
                }
                else if (!name.EndsWith(".json", StringComparison.Ordinal))
                {
                    DeleteFileOrLink(entry);
                }
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task CleanupExpiredAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            foreach (var record in records.Values.Where(item => item.ExpiresAtUtc <= DateTimeOffset.UtcNow).ToArray())
            {
                if (activeDownloads.GetValueOrDefault(record.Id) > 0)
                {
                    continue;
                }

                DeleteDirectoryOrLink(ArtifactDirectory(record.Id));
                DeleteFileOrLink(MetadataPath(record.Id));
                records.Remove(record.Id);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private async ValueTask ReleaseDownloadAsync(string id)
    {
        await gate.WaitAsync();
        try
        {
            var count = activeDownloads.GetValueOrDefault(id);
            if (count <= 1)
            {
                activeDownloads.Remove(id);
            }
            else
            {
                activeDownloads[id] = count - 1;
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task SaveRecordAsync(ArtifactRecord record, CancellationToken cancellationToken)
    {
        var finalPath = MetadataPath(record.Id);
        var temporaryPath = Path.Combine(root, $".{record.Id}.{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                             4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(stream, record, cancellationToken: cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }

            SetPrivateFilePermissions(temporaryPath);
            File.Move(temporaryPath, finalPath, overwrite: true);
            SetPrivateFilePermissions(finalPath);
        }
        finally
        {
            DeleteFileOrLink(temporaryPath);
        }
    }

    private void DeleteExtractionOutput(string path)
    {
        try
        {
            var fullPath = Path.GetFullPath(path);
            EnsureUnderRoot(fullPath);
            var directory = Path.GetDirectoryName(fullPath)!;
            if (Directory.Exists(directory) && !IsSymlink(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            logger.LogWarning("Unable to remove a temporary extraction directory.");
        }
    }

    private void DeleteRecordFiles(string id, string metadataPath)
    {
        DeleteDirectoryOrLink(ArtifactDirectory(id));
        DeleteFileOrLink(metadataPath);
    }

    private string MetadataPath(string id) => Path.Combine(root, $"{id}.json");

    private string ArtifactDirectory(string id) => Path.Combine(root, id);

    private string ArtifactFile(string id) => Path.Combine(ArtifactDirectory(id), "audio.mp3");

    private static bool IsValidId(string? id) => id is not null && IdPattern.IsMatch(id);

    private static MediaJobSnapshot ToSnapshot(ArtifactRecord record) =>
        new(record.Id, record.State, record.CreatedAtUtc, record.ExpiresAtUtc, record.FailureMessage);

    private void EnsureUnderRoot(string path)
    {
        var full = Path.GetFullPath(path);
        var prefix = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(prefix, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
        {
            throw new IOException("Artifact path is outside the configured storage root.");
        }
    }

    private static bool IsSymlink(string path)
    {
        try
        {
            return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
        }
        catch (FileNotFoundException)
        {
            return false;
        }
        catch (DirectoryNotFoundException)
        {
            return false;
        }
    }

    private static void RejectSymlink(string path)
    {
        if (IsSymlink(path))
        {
            throw new IOException("Artifact storage cannot contain symbolic links.");
        }
    }

    private static void DeleteFileOrLink(string path)
    {
        try
        {
            if (File.Exists(path) || IsSymlink(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static void DeleteDirectoryOrLink(string path)
    {
        try
        {
            if (IsSymlink(path))
            {
                Directory.Delete(path);
            }
            else if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static void SetPrivateDirectoryPermissions(string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    private static void SetPrivateFilePermissions(string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    private sealed class DownloadLeaseStream(Stream inner, Func<ValueTask> release) : Stream
    {
        private bool disposed;

        public override bool CanRead => inner.CanRead;
        public override bool CanSeek => inner.CanSeek;
        public override bool CanWrite => false;
        public override long Length => inner.Length;
        public override long Position { get => inner.Position; set => inner.Position = value; }
        public override void Flush() => inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            inner.ReadAsync(buffer, cancellationToken);
        public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing && !disposed)
            {
                disposed = true;
                inner.Dispose();
                release().AsTask().GetAwaiter().GetResult();
            }

            base.Dispose(disposing);
        }

        public override async ValueTask DisposeAsync()
        {
            if (!disposed)
            {
                disposed = true;
                await inner.DisposeAsync();
                await release();
            }

            GC.SuppressFinalize(this);
        }
    }
}
