namespace Myout.Infrastructure.Media;

public sealed class MediaExecutableNotFoundException : Exception
{
    public MediaExecutableNotFoundException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
