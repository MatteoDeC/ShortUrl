namespace ShortUrl.Infrastructure.Options;

public sealed class ShortCodeOptions
{
    public const string SectionName = "UrlShortener";

    public int Length { get; set; } = 7;

    /// <summary>
    /// Public base URL used to build the full short link (e.g. "https://myapp.com").
    /// Leave empty to auto-detect scheme+host from the incoming request (useful for local
    /// development where the port can change). Set explicitly in production, especially
    /// behind a reverse proxy/load balancer where the public domain differs from the
    /// internal Kestrel binding.
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;
    public int? DefaultExpirationDays { get; set; }
    public int MaxCustomAliasLength { get; set; } = 50;
    public int MinCustomAliasLength { get; set; } = 3;
    public bool EnableQrCodeGeneration { get; set; } = true;
    public bool EnableAnalytics { get; set; } = true;
}