namespace ShortUrl.Core.Interfaces;

/// <summary>
/// Main service interface for URL shortening operations
/// </summary>
public interface IUrlShortenerService
{
    /// <summary>
    /// Creates a new short URL
    /// </summary>
    Task<Result<ShortUrlResponse>> CreateShortUrlAsync(
        CreateShortUrlRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the original URL by short code and records a click
    /// </summary>
    Task<Result<string>> GetOriginalUrlAsync(
        string shortCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets URL information without recording a click
    /// </summary>
    Task<Result<ShortUrlResponse>> GetUrlInfoAsync(
        string shortCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets URL statistics
    /// </summary>
    Task<Result<UrlStatisticsResponse>> GetStatisticsAsync(
        string shortCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a short URL (soft delete)
    /// </summary>
    Task<Result> DeleteShortUrlAsync(
        string shortCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets paginated list of URLs
    /// </summary>
    Task<Result<PagedResponse<ShortUrlResponse>>> GetUrlsAsync(
        ListUrlsRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the expiration date of a short URL
    /// </summary>
    Task<Result<ShortUrlResponse>> UpdateShortUrlAsync(
        string shortCode,
        UpdateShortUrlRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Records per-click metadata (user agent, referrer) for analytics
    /// </summary>
    Task<Result> RecordClickDetailsAsync(
        string shortCode,
        string? userAgent,
        string? referrer,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns aggregated click timeline for a short URL
    /// </summary>
    Task<Result<ClickTimelineResponse>> GetClickTimelineAsync(
        string shortCode,
        int days = 30,
        CancellationToken cancellationToken = default);
}
