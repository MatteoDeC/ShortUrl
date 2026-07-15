namespace ShortUrl.Core.Exceptions;

/// <summary>
/// Base exception for all domain-related errors
/// </summary>
public abstract class ShortUrlException : Exception
{
    protected ShortUrlException() : base() { }

    protected ShortUrlException(string message) : base(message)
    {
    }

    protected ShortUrlException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}