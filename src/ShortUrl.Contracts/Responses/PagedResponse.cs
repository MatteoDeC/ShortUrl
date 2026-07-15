namespace ShortUrl.Contracts.Responses;

/// <summary>
/// Generic paged response wrapper
/// </summary>
public sealed record PagedResponse<T>
{
    /// <summary>
    /// The data items for current page
    /// </summary>
    public required IReadOnlyList<T> Items { get; init; }

    /// <summary>
    /// Current page number
    /// </summary>
    public required int Page { get; init; }

    /// <summary>
    /// Items per page
    /// </summary>
    public required int PageSize { get; init; }

    /// <summary>
    /// Total number of items
    /// </summary>
    public required int TotalCount { get; init; }

    /// <summary>
    /// Total number of pages
    /// </summary>
    public required int TotalPages { get; init; }

    /// <summary>
    /// Whether there is a next page
    /// </summary>
    public required bool HasNextPage { get; init; }

    /// <summary>
    /// Whether there is a previous page
    /// </summary>
    public required bool HasPreviousPage { get; init; }
}
