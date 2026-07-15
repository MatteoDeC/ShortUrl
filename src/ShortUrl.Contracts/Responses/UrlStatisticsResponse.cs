namespace ShortUrl.Contracts.Responses;

/// <summary>
/// Response containing URL statistics
/// </summary>
public sealed record UrlStatisticsResponse
{
    /// <summary>
    /// The short code
    /// </summary>
    public required string ShortCode { get; init; }

    /// <summary>
    /// The original URL
    /// </summary>
    public required string OriginalUrl { get; init; }

    /// <summary>
    /// Total number of clicks
    /// </summary>
    public required int ClickCount { get; init; }

    /// <summary>
    /// Creation timestamp
    /// </summary>
    public required DateTime CreatedAt { get; init; }

    /// <summary>
    /// Last accessed timestamp
    /// </summary>
    public DateTime? LastAccessedAt { get; init; }

    /// <summary>
    /// Days since creation
    /// </summary>
    public required int DaysSinceCreation { get; init; }

    /// <summary>
    /// Average clicks per day
    /// </summary>
    public required double AverageClicksPerDay { get; init; }

    /// <summary>
    /// Whether the URL is expired
    /// </summary>
    public required bool IsExpired { get; init; }

    /// <summary>
    /// Expiration timestamp
    /// </summary>
    public DateTime? ExpiresAt { get; init; }
}
