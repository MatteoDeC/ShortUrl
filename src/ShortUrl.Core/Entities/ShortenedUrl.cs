using ShortUrl.Core.ValueObjects;

namespace ShortUrl.Core.Entities;

/// <summary>
/// Represents a shortened URL entity
/// </summary>
public sealed class ShortenedUrl
{
    /// <summary>
    /// Unique identifier for the short URL
    /// </summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// The original long URL
    /// </summary>
    public string OriginalUrl { get; private set; } = string.Empty;

    /// <summary>
    /// The generated or custom short code
    /// </summary>
    public string ShortCode { get; private set; } = string.Empty;

    /// <summary>
    /// Optional custom alias provided by user
    /// </summary>
    public string? CustomAlias { get; private set; }

    /// <summary>
    /// UTC timestamp when the URL was created
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>
    /// Optional expiration date (null means never expires)
    /// </summary>
    public DateTime? ExpiresAt { get; private set; }

    /// <summary>
    /// Number of times the short URL has been accessed
    /// </summary>
    public int ClickCount { get; private set; }

    /// <summary>
    /// Last time the URL was accessed (null if never accessed)
    /// </summary>
    public DateTime? LastAccessedAt { get; private set; }

    /// <summary>
    /// Indicates if the URL is active (soft delete flag)
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Domain metadata derived from the original URL. Reconstructed on demand so it is always
    /// available, including for entities loaded from the database (it is intentionally not persisted).
    /// </summary>
    public UrlMetadata Metadata => UrlMetadata.Create(OriginalUrl).Value;

    private ShortenedUrl() { } // For EF Core

    /// <summary>
    /// Creates a new ShortUrl instance
    /// </summary>
    public static Result<ShortenedUrl> Create(
        string originalUrl,
        string shortCode,
        string? customAlias,
        DateTime? expiresAt)
    {
        var metadataResult = UrlMetadata.Create(originalUrl);
        if (metadataResult.IsFailure)
        {
            return Result.Failure<ShortenedUrl>(metadataResult.Error);
        }

        if (string.IsNullOrWhiteSpace(shortCode))
        {
            return Result.Failure<ShortenedUrl>("Short code cannot be empty");
        }

        if (shortCode.Length is < 3 or > 50)
        {
            return Result.Failure<ShortenedUrl>("Short code must be between 3 and 50 characters");
        }

        if (expiresAt.HasValue && expiresAt.Value <= DateTime.UtcNow)
        {
            return Result.Failure<ShortenedUrl>("Expiration date must be in the future");
        }

        var shortUrl = new ShortenedUrl
        {
            Id = Guid.NewGuid(),
            OriginalUrl = originalUrl,
            ShortCode = shortCode,
            CustomAlias = customAlias,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = expiresAt,
            ClickCount = 0,
            LastAccessedAt = null,
            IsActive = true
        };

        return Result.Success(shortUrl);
    }

    /// <summary>
    /// Checks if the URL has expired
    /// </summary>
    public bool IsExpired()
    {
        return ExpiresAt.HasValue && ExpiresAt.Value <= DateTime.UtcNow;
    }

    /// <summary>
    /// Increments the click count and updates last accessed time
    /// </summary>
    public void RecordClick()
    {
        ClickCount++;
        LastAccessedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Deactivates the URL (soft delete)
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
    }

    /// <summary>
    /// Reactivates the URL
    /// </summary>
    public void Activate()
    {
        IsActive = true;
    }

    /// <summary>
    /// Updates the expiration date
    /// </summary>
    public Result UpdateExpiration(DateTime? newExpiresAt)
    {
        if (newExpiresAt.HasValue && newExpiresAt.Value <= DateTime.UtcNow)
        {
            return Result.Failure("Expiration date must be in the future");
        }

        ExpiresAt = newExpiresAt;
        return Result.Success();
    }
}
