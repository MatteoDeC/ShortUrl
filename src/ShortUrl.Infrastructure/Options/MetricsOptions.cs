namespace ShortUrl.Infrastructure.Options;

public sealed class MetricsOptions
{
    public const string SectionName = "Metrics";

    /// <summary>
    /// When true, the Prometheus <c>/metrics</c> endpoint requires the same "X-Api-Key" header
    /// used by the admin API (see <see cref="AdminApiOptions"/>). Defaults to false so metrics
    /// scraping keeps working out of the box; enable this (or restrict access at the network/
    /// ingress level) before exposing the endpoint publicly.
    /// </summary>
    public bool RequireApiKey { get; set; }
}
