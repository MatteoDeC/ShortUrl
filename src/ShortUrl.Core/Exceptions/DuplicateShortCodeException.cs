namespace ShortUrl.Core.Exceptions;

/// <summary>
/// Exception thrown when attempting to create a URL with a duplicate short code
/// </summary>
public sealed class DuplicateShortCodeException : ShortUrlException
{
    public string ShortCode { get; }

    public DuplicateShortCodeException() : base("A URL with the given short code already exists")
    {
        ShortCode = string.Empty;
    }

    public DuplicateShortCodeException(string shortCode)
        : base($"A URL with short code '{shortCode}' already exists")
    {
        ShortCode = shortCode;
    }

    public DuplicateShortCodeException(string message, Exception innerException)
        : base(message, innerException)
    {
        ShortCode = string.Empty;
    }
}