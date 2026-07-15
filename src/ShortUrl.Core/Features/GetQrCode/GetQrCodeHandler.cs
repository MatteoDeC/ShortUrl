using ShortUrl.Core.Interfaces;

namespace ShortUrl.Core.Features.GetQrCode;

public sealed class GetQrCodeHandler(IUrlShortenerService urlShortenerService, IQrCodeService qrCodeService)
    : IRequestHandler<GetQrCodeQuery, Result<QrCodeResponse>>
{
    public async Task<Result<QrCodeResponse>> Handle(
        GetQrCodeQuery request,
        CancellationToken cancellationToken)
    {
        // Verify the URL exists before generating a QR code
        var infoResult = await urlShortenerService.GetUrlInfoAsync(request.ShortCode, cancellationToken);
        if (infoResult.IsFailure)
            return Result.Failure<QrCodeResponse>(infoResult.Error);

        return await qrCodeService.GenerateQrCodeAsync(request.ShortCode, request.Size, cancellationToken);
    }
}
