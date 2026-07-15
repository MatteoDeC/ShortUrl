namespace ShortUrl.Contracts.Requests;

/// <summary>
/// Request to create a new short URL
/// </summary>
public sealed record CreateShortUrlRequest
{
    /// <summary>
    /// The original URL to shorten
    /// </summary>
    public required string OriginalUrl { get; init; }

    /// <summary>
    /// Optional custom alias for the short code
    /// </summary>
    public string? CustomAlias { get; init; }

    /// <summary>
    /// Number of days until expiration (null = never expires)
    /// </summary>
    public int? ExpiresInDays { get; init; }
}
