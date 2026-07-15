using ShortUrl.Core.Interfaces;

namespace ShortUrl.Core.Features.GetUrlInfo;

public sealed class GetUrlInfoHandler(IUrlShortenerService urlShortenerService)
    : IRequestHandler<GetUrlInfoQuery, Result<ShortUrlResponse>>
{
    public async Task<Result<ShortUrlResponse>> Handle(
        GetUrlInfoQuery request,
        CancellationToken cancellationToken)
    {
        return await urlShortenerService.GetUrlInfoAsync(request.ShortCode, cancellationToken);
    }
}
