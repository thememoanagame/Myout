namespace Myout.Infrastructure.Media;

public sealed class MediaProcessExecutionException : Exception
{
    public MediaProcessExecutionException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
