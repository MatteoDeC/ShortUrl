namespace ShortUrl.Core.Interfaces;

/// <summary>
/// Interface for QR code generation
/// </summary>
public interface IQrCodeService
{
    /// <summary>
    /// Generates a QR code for a short URL
    /// </summary>
    Task<Result<QrCodeResponse>> GenerateQrCodeAsync(
        string shortCode,
        int size = 300,
        CancellationToken cancellationToken = default);
}
