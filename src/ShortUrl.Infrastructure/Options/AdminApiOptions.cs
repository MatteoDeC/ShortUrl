namespace ShortUrl.Infrastructure.Options;

public sealed class AdminApiOptions
{
    public const string SectionName = "AdminApi";

    /// <summary>
    /// Enables the admin endpoints (bulk operations, statistics export).
    /// Defaults to disabled so no admin surface is exposed unless explicitly configured.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Shared secret expected in the "X-Api-Key" request header for admin endpoints.
    /// Must be set via configuration/environment variable; never hardcode this value.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;
}
