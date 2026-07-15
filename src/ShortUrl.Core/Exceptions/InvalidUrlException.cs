namespace ShortUrl.Core.Exceptions;

/// <summary>
/// Exception thrown when a URL is invalid
/// </summary>
public sealed class InvalidUrlException : ShortUrlException
{
    public string Url { get; }

    public InvalidUrlException() : base("URL is invalid")
    {
        Url = string.Empty;
    }

    public InvalidUrlException(string message) : base(message)
    {
        Url = string.Empty;
    }

    public InvalidUrlException(string url, string reason)
        : base($"URL '{url}' is invalid: {reason}")
    {
        Url = url;
    }

    public InvalidUrlException(string message, Exception innerException)
        : base(message, innerException)
    {
        Url = string.Empty;
    }
}