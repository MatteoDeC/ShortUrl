namespace ShortUrl.Infrastructure.Options;

public sealed class CacheOptions
{
    public const string SectionName = "Caching";

    public bool Enabled { get; set; } = true;
    public int AbsoluteExpirationMinutes { get; set; } = 60;
    public int SlidingExpirationMinutes { get; set; } = 10;
    public int MaxCacheSize { get; set; } = 1000;
}