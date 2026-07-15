namespace ShortUrl.Core.Exceptions;

/// <summary>
/// Exception thrown when a URL is not found
/// </summary>
public sealed class UrlNotFoundException : ShortUrlException
{
    public string ShortCode { get; }

    public UrlNotFoundException() : base("URL was not found")
    {
        ShortCode = string.Empty;
    }

    public UrlNotFoundException(string shortCode)
        : base($"URL with short code '{shortCode}' was not found")
    {
        ShortCode = shortCode;
    }

    public UrlNotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
        ShortCode = string.Empty;
    }
}