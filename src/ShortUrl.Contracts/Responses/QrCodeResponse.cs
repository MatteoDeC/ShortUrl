namespace ShortUrl.Contracts.Responses;

/// <summary>
/// Response containing QR code data
/// </summary>
public sealed record QrCodeResponse
{
    /// <summary>
    /// The short code
    /// </summary>
    public required string ShortCode { get; init; }

    /// <summary>
    /// The short URL that the QR code points to
    /// </summary>
    public required string ShortUrl { get; init; }

    /// <summary>
    /// Base64 encoded QR code image
    /// </summary>
    public required string QrCodeBase64 { get; init; }

    /// <summary>
    /// MIME type of the image
    /// </summary>
    public required string MimeType { get; init; }
}
