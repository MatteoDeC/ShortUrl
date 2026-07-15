namespace ShortUrl.Infrastructure.Services;

using QRCoder;
using ShortUrl.Infrastructure.Options;

public sealed class QrCodeService : IQrCodeService
{
    private readonly IOptions<ShortCodeOptions> options;
    private readonly IHttpContextAccessor httpContextAccessor;
    private readonly ILogger<QrCodeService> logger;

    public QrCodeService(
        IOptions<ShortCodeOptions> options,
        IHttpContextAccessor httpContextAccessor,
        ILogger<QrCodeService> logger)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task<Result<QrCodeResponse>> GenerateQrCodeAsync(
        string shortCode, int size = 300, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(shortCode))
            return Task.FromResult(Result.Failure<QrCodeResponse>("Short code cannot be empty"));

        if (!options.Value.EnableQrCodeGeneration)
            return Task.FromResult(Result.Failure<QrCodeResponse>("QR code generation is disabled"));

        // Clamp size between 100px and 1000px
        var pixelsPerModule = Math.Clamp(size / 21, 5, 50); // 21 modules in a typical QR

        var shortUrl = $"{ResolveBaseUrl()}/{shortCode}";

        using var generator = new QRCodeGenerator();
        var data = generator.CreateQrCode(shortUrl, QRCodeGenerator.ECCLevel.Q);
        var qrCode = new PngByteQRCode(data);
        using var _ = qrCode as IDisposable;
        var pngBytes = qrCode.GetGraphic(pixelsPerModule);
        var base64 = Convert.ToBase64String(pngBytes);

        logger.LogDebug("Generated QR code for short code: {ShortCode}", shortCode);

        var response = new QrCodeResponse
        {
            ShortCode = shortCode,
            ShortUrl = shortUrl,
            QrCodeBase64 = base64,
            MimeType = "image/png"
        };

        return Task.FromResult(Result.Success(response));
    }

    /// <summary>
    /// Resolves the public base URL used to build the short link encoded in the QR code:
    /// the explicitly configured <c>UrlShortener:BaseUrl</c> takes precedence; otherwise it is
    /// derived from the current request's scheme and host.
    /// </summary>
    private string ResolveBaseUrl()
    {
        if (!string.IsNullOrWhiteSpace(options.Value.BaseUrl))
            return options.Value.BaseUrl.TrimEnd('/');

        var request = httpContextAccessor.HttpContext?.Request;
        return request is not null
            ? $"{request.Scheme}://{request.Host}"
            : string.Empty;
    }
}
