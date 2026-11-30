namespace Myout.Media;

public sealed record MediaExtractionResult(
    string? FilePath,
    MediaExtractionFailure? Failure)
{
    public bool IsSuccess => FilePath is not null;

    public static MediaExtractionResult Success(string filePath) => new(filePath, null);

    public static MediaExtractionResult Failed(MediaExtractionFailure failure) => new(null, failure);
}
