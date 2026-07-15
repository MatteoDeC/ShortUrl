namespace ShortUrl.Contracts.Responses;

/// <summary>
/// Response containing short URL information
/// </summary>
public sealed record ShortUrlResponse
{
    /// <summary>
    /// Unique identifier
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// The short code
    /// </summary>
    public required string ShortCode { get; init; }

    /// <summary>
    /// The complete short URL
    /// </summary>
    public required string ShortUrl { get; init; }

    /// <summary>
    /// The original URL
    /// </summary>
    public required string OriginalUrl { get; init; }

    /// <summary>
    /// Custom alias if provided
    /// </summary>
    public string? CustomAlias { get; init; }

    /// <summary>
    /// Creation timestamp
    /// </summary>
    public required DateTime CreatedAt { get; init; }

    /// <summary>
    /// Expiration timestamp
    /// </summary>
    public DateTime? ExpiresAt { get; init; }

    /// <summary>
    /// Whether the URL is active
    /// </summary>
    public required bool IsActive { get; init; }

    /// <summary>
    /// Number of clicks
    /// </summary>
    public required int ClickCount { get; init; }
}
