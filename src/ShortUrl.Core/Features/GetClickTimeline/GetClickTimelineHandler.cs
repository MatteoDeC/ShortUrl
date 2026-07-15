using ShortUrl.Core.Interfaces;

namespace ShortUrl.Core.Features.GetClickTimeline;

public sealed class GetClickTimelineHandler(IUrlShortenerService urlShortenerService)
    : IRequestHandler<GetClickTimelineQuery, Result<ClickTimelineResponse>>
{
    public async Task<Result<ClickTimelineResponse>> Handle(
        GetClickTimelineQuery request,
        CancellationToken cancellationToken)
    {
        return await urlShortenerService.GetClickTimelineAsync(request.ShortCode, request.Days, cancellationToken);
    }
}
