namespace ShortUrl.Core.Entities;

public sealed class UrlClickRecord
{
    private static readonly string[] BotKeywords = ["bot", "crawler", "spider", "scraper", "slurp", "facebookexternalhit"];

#pragma warning disable S1144 // Private setter required by EF Core for entity materialization
    public long Id { get; private set; }
#pragma warning restore S1144
    public string ShortCode { get; private set; } = string.Empty;
    public DateTime ClickedAt { get; private set; }
    public string? UserAgent { get; private set; }
    public string? Referrer { get; private set; }
    public bool IsBot { get; private set; }

    private UrlClickRecord() { }

    public static UrlClickRecord Create(string shortCode, string? userAgent, string? referrer)
    {
        var ua = userAgent is { Length: > 500 } ? userAgent[..500] : userAgent;
        var ref_ = referrer is { Length: > 500 } ? referrer[..500] : referrer;

        return new UrlClickRecord
        {
            ShortCode = shortCode,
            ClickedAt = DateTime.UtcNow,
            UserAgent = ua,
            Referrer = ref_,
            IsBot = DetectBot(ua)
        };
    }

    private static bool DetectBot(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
            return false;
        return BotKeywords.Any(k => userAgent.Contains(k, StringComparison.OrdinalIgnoreCase));
    }
}
