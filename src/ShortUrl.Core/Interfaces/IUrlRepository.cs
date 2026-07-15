using ShortUrl.Core.Entities;

namespace ShortUrl.Core.Interfaces;
/// <summary>
/// Repository interface for URL persistence operations
/// </summary>
public interface IUrlRepository
{
    /// <summary>
    /// Adds a new URL to the repository
    /// </summary>
    Task<Result<ShortenedUrl>> AddAsync(ShortenedUrl url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a URL by its short code
    /// </summary>
    Task<Result<ShortenedUrl>> GetByShortCodeAsync(string shortCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a URL by its ID
    /// </summary>
    Task<Result<ShortenedUrl>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a short code already exists
    /// </summary>
    Task<bool> ExistsAsync(string shortCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing URL
    /// </summary>
    Task<Result> UpdateAsync(ShortenedUrl url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a URL (soft delete)
    /// </summary>
    Task<Result> DeleteAsync(string shortCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all URLs with optional filtering
    /// </summary>
    Task<IReadOnlyList<ShortenedUrl>> GetAllAsync(
        bool? isActive = null,
        bool? isExpired = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets paginated URLs
    /// </summary>
    Task<(IReadOnlyList<ShortenedUrl> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        bool? isActive = null,
        bool? isExpired = null,
        string? searchTerm = null,
        string sortBy = "CreatedAt",
        bool ascending = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the total count of URLs
    /// </summary>
    Task<int> GetCountAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all expired URLs
    /// </summary>
    Task<IReadOnlyList<ShortenedUrl>> GetExpiredUrlsAsync(CancellationToken cancellationToken = default);
}
