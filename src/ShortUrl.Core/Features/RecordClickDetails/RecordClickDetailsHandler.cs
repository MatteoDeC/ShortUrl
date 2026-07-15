using ShortUrl.Core.Interfaces;

namespace ShortUrl.Core.Features.RecordClickDetails;

public sealed class RecordClickDetailsHandler(IUrlShortenerService urlShortenerService)
    : IRequestHandler<RecordClickDetailsCommand, Result>
{
    public async Task<Result> Handle(
        RecordClickDetailsCommand request,
        CancellationToken cancellationToken)
    {
        return await urlShortenerService.RecordClickDetailsAsync(
            request.ShortCode,
            request.UserAgent,
            request.Referrer,
            cancellationToken);
    }
}
