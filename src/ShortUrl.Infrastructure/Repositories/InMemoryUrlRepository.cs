// ShortUrl.Infrastructure/Repositories/InMemoryUrlRepository.cs
namespace ShortUrl.Infrastructure.Repositories;

using ShortUrl.Core.Entities;

/// <summary>
/// Thread-safe in-memory implementation of URL repository
/// </summary>
public sealed class InMemoryUrlRepository : IUrlRepository
{
    private readonly ConcurrentDictionary<string, ShortenedUrl> urlsByShortCode = new();
    private readonly ConcurrentDictionary<Guid, string> shortCodeById = new();
    private readonly ILogger<InMemoryUrlRepository> logger;

    public InMemoryUrlRepository(ILogger<InMemoryUrlRepository> logger)
    {
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task<Result<ShortenedUrl>> AddAsync(ShortenedUrl url, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(url);

        if (urlsByShortCode.ContainsKey(url.ShortCode))
        {
            logger.LogWarning("Attempted to add duplicate short code: {ShortCode}", url.ShortCode);
            return Task.FromResult(Result.Failure<ShortenedUrl>($"Short code '{url.ShortCode}' already exists"));
        }

        if (urlsByShortCode.TryAdd(url.ShortCode, url) && shortCodeById.TryAdd(url.Id, url.ShortCode))
        {
            logger.LogInformation("Added new URL with short code: {ShortCode}", url.ShortCode);
            return Task.FromResult(Result.Success(url));
        }

        logger.LogError("Failed to add URL with short code: {ShortCode}", url.ShortCode);
        return Task.FromResult(Result.Failure<ShortenedUrl>("Failed to add URL to repository"));
    }

    public Task<Result<ShortenedUrl>> GetByShortCodeAsync(string shortCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(shortCode))
        {
            return Task.FromResult(Result.Failure<ShortenedUrl>("Short code cannot be empty"));
        }

        if (urlsByShortCode.TryGetValue(shortCode, out var url))
        {
            logger.LogDebug("Found URL for short code: {ShortCode}", shortCode);
            return Task.FromResult(Result.Success(url));
        }

        logger.LogWarning("URL not found for short code: {ShortCode}", shortCode);
        return Task.FromResult(Result.Failure<ShortenedUrl>($"URL with short code '{shortCode}' not found"));
    }

    public Task<Result<ShortenedUrl>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (shortCodeById.TryGetValue(id, out var shortCode) &&
            urlsByShortCode.TryGetValue(shortCode, out var url))
        {
            logger.LogDebug("Found URL for ID: {Id}", id);
            return Task.FromResult(Result.Success(url));
        }

        logger.LogWarning("URL not found for ID: {Id}", id);
        return Task.FromResult(Result.Failure<ShortenedUrl>($"URL with ID '{id}' not found"));
    }

    public Task<bool> ExistsAsync(string shortCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(shortCode))
        {
            return Task.FromResult(false);
        }

        return Task.FromResult(urlsByShortCode.ContainsKey(shortCode));
    }

    public Task<Result> UpdateAsync(ShortenedUrl url, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(url);

        if (!urlsByShortCode.ContainsKey(url.ShortCode))
        {
            logger.LogWarning("Attempted to update non-existent URL: {ShortCode}", url.ShortCode);
            return Task.FromResult(Result.Failure($"URL with short code '{url.ShortCode}' not found"));
        }

        urlsByShortCode[url.ShortCode] = url;
        logger.LogInformation("Updated URL with short code: {ShortCode}", url.ShortCode);
        return Task.FromResult(Result.Success());
    }

    public Task<Result> DeleteAsync(string shortCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(shortCode))
        {
            return Task.FromResult(Result.Failure("Short code cannot be empty"));
        }

        if (urlsByShortCode.TryGetValue(shortCode, out var url))
        {
            url.Deactivate();
            logger.LogInformation("Soft deleted URL with short code: {ShortCode}", shortCode);
            return Task.FromResult(Result.Success());
        }

        logger.LogWarning("Attempted to delete non-existent URL: {ShortCode}", shortCode);
        return Task.FromResult(Result.Failure($"URL with short code '{shortCode}' not found"));
    }

    public Task<IReadOnlyList<ShortenedUrl>> GetAllAsync(
        bool? isActive = null,
        bool? isExpired = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var query = urlsByShortCode.Values.AsEnumerable();

        if (isActive.HasValue)
        {
            query = query.Where(u => u.IsActive == isActive.Value);
        }

        if (isExpired.HasValue)
        {
            query = query.Where(u => u.IsExpired() == isExpired.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(u =>
                u.ShortCode.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                u.OriginalUrl.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                (u.CustomAlias?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var results = query.ToList().AsReadOnly();
        logger.LogDebug("Retrieved {Count} URLs", results.Count);
        return Task.FromResult<IReadOnlyList<ShortenedUrl>>(results);
    }

    public Task<(IReadOnlyList<ShortenedUrl> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        bool? isActive = null,
        bool? isExpired = null,
        string? searchTerm = null,
        string sortBy = "CreatedAt",
        bool ascending = false,
        CancellationToken cancellationToken = default)
    {
        sortBy ??= "CreatedAt";
        var query = urlsByShortCode.Values.AsEnumerable();

        if (isActive.HasValue)
        {
            query = query.Where(u => u.IsActive == isActive.Value);
        }

        if (isExpired.HasValue)
        {
            query = query.Where(u => u.IsExpired() == isExpired.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(u =>
                u.ShortCode.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                u.OriginalUrl.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                (u.CustomAlias?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        query = sortBy.ToUpperInvariant() switch
        {
            "CLICKCOUNT" => ascending ? query.OrderBy(u => u.ClickCount) : query.OrderByDescending(u => u.ClickCount),
            "SHORTCODE" => ascending ? query.OrderBy(u => u.ShortCode) : query.OrderByDescending(u => u.ShortCode),
            "LASTACCESSEDAT" => ascending ? query.OrderBy(u => u.LastAccessedAt) : query.OrderByDescending(u => u.LastAccessedAt),
            _ => ascending ? query.OrderBy(u => u.CreatedAt) : query.OrderByDescending(u => u.CreatedAt)
        };

        var totalCount = query.Count();
        var items = query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList()
            .AsReadOnly();

        logger.LogDebug("Retrieved page {Page} with {Count} items (total: {Total})", page, items.Count, totalCount);
        return Task.FromResult<(IReadOnlyList<ShortenedUrl>, int)>((items, totalCount));
    }

    public Task<int> GetCountAsync(CancellationToken cancellationToken = default)
    {
        var count = urlsByShortCode.Count;
        return Task.FromResult(count);
    }

    public Task<IReadOnlyList<ShortenedUrl>> GetExpiredUrlsAsync(CancellationToken cancellationToken = default)
    {
        var expiredUrls = urlsByShortCode.Values
            .Where(u => u.IsExpired())
            .ToList()
            .AsReadOnly();

        logger.LogDebug("Found {Count} expired URLs", expiredUrls.Count);
        return Task.FromResult<IReadOnlyList<ShortenedUrl>>(expiredUrls);
    }
}