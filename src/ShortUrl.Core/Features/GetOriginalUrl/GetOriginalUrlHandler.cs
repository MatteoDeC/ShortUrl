using ShortUrl.Core.Interfaces;

namespace ShortUrl.Core.Features.GetOriginalUrl;

public sealed class GetOriginalUrlHandler(IUrlShortenerService urlShortenerService)
    : IRequestHandler<GetOriginalUrlQuery, Result<string>>
{
    public async Task<Result<string>> Handle(
        GetOriginalUrlQuery request,
        CancellationToken cancellationToken)
    {
        return await urlShortenerService.GetOriginalUrlAsync(request.ShortCode, cancellationToken);
    }
}
