namespace ShortUrl.Core.ValueObjects;

using System.Net;
using System.Text.RegularExpressions;

/// <summary>
/// Value object representing URL metadata and validation
/// </summary>
public sealed partial class UrlMetadata
{
    private const int MaxUrlLength = 2048;
    private static readonly string[] BlacklistedDomains =
    {
        "localhost",
        "127.0.0.1",
        "0.0.0.0",
        "::1",
        "[::1]",
        "0:0:0:0:0:0:0:1"
    };

    // Private IPv4 ranges: 10.x, 172.16–31.x, 192.168.x
    private static bool IsPrivateIpAddress(string host)
    {
        if (!IPAddress.TryParse(host, out var ip))
            return false;
        var bytes = ip.MapToIPv4().GetAddressBytes();
        return bytes[0] == 10
            || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
            || (bytes[0] == 192 && bytes[1] == 168)
            || (bytes[0] == 169 && bytes[1] == 254); // link-local
    }

    /// <summary>
    /// The validated URL string
    /// </summary>
    public string Url { get; private init; } = string.Empty;

    /// <summary>
    /// The domain/host extracted from the URL
    /// </summary>
    public string Domain { get; private init; } = string.Empty;

    /// <summary>
    /// The URL scheme (http, https)
    /// </summary>
    public string Scheme { get; private init; } = string.Empty;

    /// <summary>
    /// Indicates if the URL uses HTTPS
    /// </summary>
    public bool IsSecure { get; private init; }

    private UrlMetadata() { }

    /// <summary>
    /// Creates and validates a UrlMetadata instance
    /// </summary>
    public static Result<UrlMetadata> Create(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return Result.Failure<UrlMetadata>("URL cannot be empty");
        }

        if (url.Length > MaxUrlLength)
        {
            return Result.Failure<UrlMetadata>($"URL cannot exceed {MaxUrlLength} characters");
        }

        // Basic format validation
        if (!UrlRegex().IsMatch(url))
        {
            return Result.Failure<UrlMetadata>("URL format is invalid");
        }

        // Try to parse as URI
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return Result.Failure<UrlMetadata>("URL is not a valid absolute URI");
        }

        // Check scheme
        if (uri.Scheme is not "http" and not "https")
        {
            return Result.Failure<UrlMetadata>("URL must use HTTP or HTTPS protocol");
        }

        // Check for blacklisted domains and private IP ranges (SSRF prevention)
        if (BlacklistedDomains.Any(bd => uri.Host.Contains(bd, StringComparison.OrdinalIgnoreCase)) || IsPrivateIpAddress(uri.Host))
        {
            return Result.Failure<UrlMetadata>("URL domain is not allowed");
        }

        var metadata = new UrlMetadata
        {
            Url = url,
            Domain = uri.Host,
            Scheme = uri.Scheme,
            IsSecure = uri.Scheme == "https"
        };

        return Result.Success(metadata);
    }

    /// <summary>
    /// Regex pattern for URL validation
    /// </summary>
    [GeneratedRegex(
        @"^https?:\/\/(www\.)?[-a-zA-Z0-9@:%._\+~#=]{1,256}\.[a-zA-Z0-9()]{1,6}\b([-a-zA-Z0-9()@:%_\+.~#?&//=]*)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex UrlRegex();

    public override bool Equals(object? obj)
    {
        return obj is UrlMetadata other && Url == other.Url;
    }

    public override int GetHashCode()
    {
        return Url.GetHashCode(StringComparison.OrdinalIgnoreCase);
    }
}