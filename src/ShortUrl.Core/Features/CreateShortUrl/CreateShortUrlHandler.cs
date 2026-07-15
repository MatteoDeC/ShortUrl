using ShortUrl.Core.Interfaces;

namespace ShortUrl.Core.Features.CreateShortUrl;

public sealed class CreateShortUrlHandler(IUrlShortenerService urlShortenerService)
    : IRequestHandler<CreateShortUrlCommand, Result<ShortUrlResponse>>
{
    public async Task<Result<ShortUrlResponse>> Handle(
        CreateShortUrlCommand request,
        CancellationToken cancellationToken)
    {
        var createRequest = new CreateShortUrlRequest
        {
            OriginalUrl = request.OriginalUrl,
            CustomAlias = request.CustomAlias,
            ExpiresInDays = request.ExpiresInDays
        };

        return await urlShortenerService.CreateShortUrlAsync(createRequest, cancellationToken);
    }
}
