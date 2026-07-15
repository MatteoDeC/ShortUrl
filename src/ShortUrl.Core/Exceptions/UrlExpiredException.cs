namespace ShortUrl.Core.Exceptions;

/// <summary>
/// Exception thrown when a URL has expired
/// </summary>
public sealed class UrlExpiredException : ShortUrlException
{
    public string ShortCode { get; }
    public DateTime ExpiredAt { get; }

    public UrlExpiredException() : base("URL has expired")
    {
        ShortCode = string.Empty;
        ExpiredAt = default;
    }

    public UrlExpiredException(string message) : base(message)
    {
        ShortCode = string.Empty;
        ExpiredAt = default;
    }

    public UrlExpiredException(string shortCode, DateTime expiredAt)
        : base($"URL with short code '{shortCode}' expired at {expiredAt:u}")
    {
        ShortCode = shortCode;
        ExpiredAt = expiredAt;
    }

    public UrlExpiredException(string message, Exception innerException)
        : base(message, innerException)
    {
        ShortCode = string.Empty;
        ExpiredAt = default;
    }
}