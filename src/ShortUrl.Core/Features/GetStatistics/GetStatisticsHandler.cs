using ShortUrl.Core.Interfaces;

namespace ShortUrl.Core.Features.GetStatistics;

public sealed class GetStatisticsHandler(IUrlShortenerService urlShortenerService)
    : IRequestHandler<GetStatisticsQuery, Result<UrlStatisticsResponse>>
{
    public async Task<Result<UrlStatisticsResponse>> Handle(
        GetStatisticsQuery request,
        CancellationToken cancellationToken)
    {
        return await urlShortenerService.GetStatisticsAsync(request.ShortCode, cancellationToken);
    }
}
