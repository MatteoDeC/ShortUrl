namespace ShortUrl.Infrastructure.Repositories;

using Microsoft.EntityFrameworkCore;
using ShortUrl.Core.Entities;
using ShortUrl.Infrastructure.Data;

/// <summary>
/// Entity Framework Core implementation of the URL repository.
/// Registered in DI when a Database:Provider is configured in appsettings.json.
/// </summary>
public sealed class EfUrlRepository : IUrlRepository
{
    private readonly ShortUrlDbContext context;
    private readonly ILogger<EfUrlRepository> logger;

    public EfUrlRepository(ShortUrlDbContext context, ILogger<EfUrlRepository> logger)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Result<ShortenedUrl>> AddAsync(ShortenedUrl url, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(url);

        if (await context.ShortenedUrls.AnyAsync(u => u.ShortCode == url.ShortCode, cancellationToken))
        {
            logger.LogWarning("Attempted to add duplicate short code: {ShortCode}", url.ShortCode);
            return Result.Failure<ShortenedUrl>($"Short code '{url.ShortCode}' already exists");
        }

        await context.ShortenedUrls.AddAsync(url, cancellationToken);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            // Handles the race where a concurrent request inserts the same short code
            // between the existence check above and SaveChanges (unique index violation).
            logger.LogWarning(ex, "Concurrent insert conflict for short code: {ShortCode}", url.ShortCode);
            return Result.Failure<ShortenedUrl>($"Short code '{url.ShortCode}' already exists");
        }

        logger.LogInformation("Added new URL with short code: {ShortCode}", url.ShortCode);
        return Result.Success(url);
    }

    public async Task<Result<ShortenedUrl>> GetByShortCodeAsync(string shortCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(shortCode))
            return Result.Failure<ShortenedUrl>("Short code cannot be empty");

        var url = await context.ShortenedUrls
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.ShortCode == shortCode, cancellationToken);

        if (url is null)
        {
            logger.LogWarning("URL not found for short code: {ShortCode}", shortCode);
            return Result.Failure<ShortenedUrl>($"URL with short code '{shortCode}' not found");
        }

        logger.LogDebug("Found URL for short code: {ShortCode}", shortCode);
        return Result.Success(url);
    }

    public async Task<Result<ShortenedUrl>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var url = await context.ShortenedUrls
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

        if (url is null)
        {
            logger.LogWarning("URL not found for ID: {Id}", id);
            return Result.Failure<ShortenedUrl>($"URL with ID '{id}' not found");
        }

        logger.LogDebug("Found URL for ID: {Id}", id);
        return Result.Success(url);
    }

    public async Task<bool> ExistsAsync(string shortCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(shortCode))
            return false;
        return await context.ShortenedUrls.AnyAsync(u => u.ShortCode == shortCode, cancellationToken);
    }

    public async Task<Result> UpdateAsync(ShortenedUrl url, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(url);

        if (!await context.ShortenedUrls.AnyAsync(u => u.ShortCode == url.ShortCode, cancellationToken))
            return Result.Failure($"URL with short code '{url.ShortCode}' not found");

        context.ShortenedUrls.Update(url);
        await context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(string shortCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(shortCode))
            return Result.Failure("Short code cannot be empty");

        var url = await context.ShortenedUrls
            .FirstOrDefaultAsync(u => u.ShortCode == shortCode, cancellationToken);

        if (url is null)
            return Result.Failure($"URL with short code '{shortCode}' not found");

        url.Deactivate();
        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Soft-deleted URL with short code: {ShortCode}", shortCode);
        return Result.Success();
    }

    public async Task<IReadOnlyList<ShortenedUrl>> GetAllAsync(
        bool? isActive = null, bool? isExpired = null, string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var query = context.ShortenedUrls.AsNoTracking().AsQueryable();

        query = ApplyFilters(query, isActive, isExpired, searchTerm);

        var items = await query.ToListAsync(cancellationToken);
        return items.AsReadOnly();
    }

    public async Task<(IReadOnlyList<ShortenedUrl> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, bool? isActive = null, bool? isExpired = null,
        string? searchTerm = null, string sortBy = "CreatedAt", bool ascending = false,
        CancellationToken cancellationToken = default)
    {
        var query = context.ShortenedUrls.AsNoTracking().AsQueryable();

        query = ApplyFilters(query, isActive, isExpired, searchTerm);
        query = ApplySorting(query, sortBy, ascending);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items.AsReadOnly(), totalCount);
    }

    public async Task<int> GetCountAsync(CancellationToken cancellationToken = default)
        => await context.ShortenedUrls.CountAsync(cancellationToken);

    public async Task<IReadOnlyList<ShortenedUrl>> GetExpiredUrlsAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var items = await context.ShortenedUrls
            .AsNoTracking()
            .Where(u => u.ExpiresAt.HasValue && u.ExpiresAt.Value <= now)
            .ToListAsync(cancellationToken);

        return items.AsReadOnly();
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    private static IQueryable<ShortenedUrl> ApplyFilters(
        IQueryable<ShortenedUrl> query, bool? isActive, bool? isExpired, string? searchTerm)
    {
        if (isActive.HasValue)
            query = query.Where(u => u.IsActive == isActive.Value);

        if (isExpired.HasValue)
        {
            var now = DateTime.UtcNow;
            query = isExpired.Value
                ? query.Where(u => u.ExpiresAt.HasValue && u.ExpiresAt.Value <= now)
                : query.Where(u => !u.ExpiresAt.HasValue || u.ExpiresAt.Value > now);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            // Case-insensitive search consistent with InMemoryUrlRepository. ToUpper()/Contains() are
            // translated by EF Core to a SQL UPPER(...) LIKE '%...%' predicate (evaluated server-side
            // with the database collation), so the culture/StringComparison analyzer suggestions do
            // not apply here.
#pragma warning disable CA1304, CA1311, CA1862
            var term = searchTerm.ToUpperInvariant();
            query = query.Where(u =>
                u.ShortCode.ToUpper().Contains(term) ||
                u.OriginalUrl.ToUpper().Contains(term) ||
                (u.CustomAlias != null && u.CustomAlias.ToUpper().Contains(term)));
#pragma warning restore CA1304, CA1311, CA1862
        }

        return query;
    }

    private static IQueryable<ShortenedUrl> ApplySorting(
        IQueryable<ShortenedUrl> query, string sortBy, bool ascending)
    {
        sortBy ??= "CreatedAt";
        return sortBy.ToUpperInvariant() switch
        {
            "CLICKCOUNT" => ascending
                ? query.OrderBy(u => u.ClickCount)
                : query.OrderByDescending(u => u.ClickCount),
            "SHORTCODE" => ascending
                ? query.OrderBy(u => u.ShortCode)
                : query.OrderByDescending(u => u.ShortCode),
            "LASTACCESSEDAT" => ascending
                ? query.OrderBy(u => u.LastAccessedAt)
                : query.OrderByDescending(u => u.LastAccessedAt),
            _ => ascending
                ? query.OrderBy(u => u.CreatedAt)
                : query.OrderByDescending(u => u.CreatedAt)
        };
    }
}
