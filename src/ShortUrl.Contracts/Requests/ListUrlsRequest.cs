namespace ShortUrl.Contracts.Requests;

/// <summary>
/// Request to list URLs with pagination and filters
/// </summary>
public sealed record ListUrlsRequest
{
    /// <summary>
    /// Page number (1-based)
    /// </summary>
    public int Page { get; init; } = 1;

    /// <summary>
    /// Number of items per page
    /// </summary>
    public int PageSize { get; init; } = 10;

    /// <summary>
    /// Filter by active status (null = all)
    /// </summary>
    public bool? IsActive { get; init; }

    /// <summary>
    /// Filter by expired status (null = all)
    /// </summary>
    public bool? IsExpired { get; init; }

    /// <summary>
    /// Search term for URL or short code
    /// </summary>
    public string? SearchTerm { get; init; }

    /// <summary>
    /// Sort field
    /// </summary>
    public string SortBy { get; init; } = "CreatedAt";

    /// <summary>
    /// Sort direction (true = ascending, false = descending)
    /// </summary>
    public bool Ascending { get; init; }
}
