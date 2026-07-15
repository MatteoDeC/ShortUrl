namespace ShortUrl.Contracts.Requests;

/// <summary>
/// Request to update an existing short URL
/// </summary>
public sealed record UpdateShortUrlRequest
{
    /// <summary>
    /// New expiration date in days (null = never expires)
    /// </summary>
    public int? ExpiresInDays { get; init; }
}
