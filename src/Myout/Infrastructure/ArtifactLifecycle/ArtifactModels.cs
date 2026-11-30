namespace Myout.Infrastructure.ArtifactLifecycle;

public enum MediaJobState
{
    Pending,
    Processing,
    Completed,
    Failed,
    Expired
}

public sealed record MediaJobSnapshot(
    string Id,
    MediaJobState State,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    string? FailureMessage = null);

internal sealed record ArtifactRecord(
    string Id,
    MediaJobState State,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    string? FailureMessage = null);

public enum ArtifactDownloadStatus
{
    Found,
    Missing,
    Expired
}

public sealed record ArtifactDownloadResult(
    ArtifactDownloadStatus Status,
    Stream? Stream = null,
    string? FileName = null);

public sealed class ArtifactStorageOptions
{
    public const string SectionName = "Artifacts";

    public string Directory { get; set; } = "/var/lib/myout/artifacts";

    public TimeSpan Retention { get; set; } = TimeSpan.FromHours(12);

    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromSeconds(15);
}
