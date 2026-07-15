using ShortUrl.Core.Interfaces;

namespace ShortUrl.Core.Features.DeleteShortUrl;

public sealed class DeleteShortUrlHandler(IUrlShortenerService urlShortenerService)
    : IRequestHandler<DeleteShortUrlCommand, Result>
{
    public async Task<Result> Handle(
        DeleteShortUrlCommand request,
        CancellationToken cancellationToken)
    {
        return await urlShortenerService.DeleteShortUrlAsync(request.ShortCode, cancellationToken);
    }
}