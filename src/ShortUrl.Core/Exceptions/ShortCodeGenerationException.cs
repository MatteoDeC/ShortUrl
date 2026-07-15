namespace ShortUrl.Core.Exceptions;

/// <summary>
/// Exception thrown when short code generation fails
/// </summary>
public sealed class ShortCodeGenerationException : ShortUrlException
{
    public ShortCodeGenerationException() : base("Failed to generate short code") { }

    public ShortCodeGenerationException(string message)
        : base($"Failed to generate short code: {message}")
    {
    }

    public ShortCodeGenerationException(string message, Exception innerException)
        : base($"Failed to generate short code: {message}", innerException)
    {
    }
}