namespace ShortUrl.Infrastructure.Services;

using System.Text.Json;
using ShortUrl.Infrastructure.Options;

public sealed class CacheService : ICacheService
{
    private readonly IMemoryCache cache;
    private readonly ILogger<CacheService> logger;
    private readonly IOptions<CacheOptions> options;

    public CacheService(
        IMemoryCache cache,
        ILogger<CacheService> logger,
        IOptions<CacheOptions> options)
    {
        this.cache = cache ?? throw new ArgumentNullException(nameof(cache));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Cache key cannot be empty", nameof(key));
        }

        if (!options.Value.Enabled)
        {
            return Task.FromResult<T?>(null);
        }

        if (cache.TryGetValue(key, out T? value))
        {
            logger.LogDebug("Cache hit for key: {Key}", key);
            return Task.FromResult(value);
        }

        logger.LogDebug("Cache miss for key: {Key}", key);
        return Task.FromResult<T?>(null);
    }

    public Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? absoluteExpiration = null,
        TimeSpan? slidingExpiration = null,
        CancellationToken cancellationToken = default) where T : class
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Cache key cannot be empty", nameof(key));
        }

        ArgumentNullException.ThrowIfNull(value);

        if (!options.Value.Enabled)
        {
            return Task.CompletedTask;
        }

        var cacheEntryOptions = new MemoryCacheEntryOptions
        {
            Size = CalculateSize(value)
        };

        if (absoluteExpiration.HasValue)
        {
            cacheEntryOptions.AbsoluteExpirationRelativeToNow = absoluteExpiration.Value;
        }
        else if (options.Value.AbsoluteExpirationMinutes > 0)
        {
            cacheEntryOptions.AbsoluteExpirationRelativeToNow =
                TimeSpan.FromMinutes(options.Value.AbsoluteExpirationMinutes);
        }

        if (slidingExpiration.HasValue)
        {
            cacheEntryOptions.SlidingExpiration = slidingExpiration.Value;
        }
        else if (options.Value.SlidingExpirationMinutes > 0)
        {
            cacheEntryOptions.SlidingExpiration =
                TimeSpan.FromMinutes(options.Value.SlidingExpirationMinutes);
        }

        cache.Set(key, value, cacheEntryOptions);
        logger.LogDebug("Cached value for key: {Key}", key);

        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Cache key cannot be empty", nameof(key));
        }

        if (!options.Value.Enabled)
        {
            return Task.CompletedTask;
        }

        cache.Remove(key);
        logger.LogDebug("Removed cache entry for key: {Key}", key);

        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return Task.FromResult(false);
        }

        if (!options.Value.Enabled)
        {
            return Task.FromResult(false);
        }

        var exists = cache.TryGetValue(key, out _);
        return Task.FromResult(exists);
    }

    private static long CalculateSize<T>(T value) where T : class
    {
        try
        {
            var json = JsonSerializer.Serialize(value);
            return json.Length;
        }
        catch
        {
            return 1;
        }
    }
}