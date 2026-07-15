using ShortUrl.Core.Interfaces;

namespace ShortUrl.Core.Features.UpdateShortUrl;

public sealed class UpdateShortUrlHandler(IUrlShortenerService urlShortenerService)
    : IRequestHandler<UpdateShortUrlCommand, Result<ShortUrlResponse>>
{
    public async Task<Result<ShortUrlResponse>> Handle(
        UpdateShortUrlCommand request, CancellationToken cancellationToken)
    {
        var updateRequest = new UpdateShortUrlRequest { ExpiresInDays = request.ExpiresInDays };
        return await urlShortenerService.UpdateShortUrlAsync(request.ShortCode, updateRequest, cancellationToken);
    }
}
