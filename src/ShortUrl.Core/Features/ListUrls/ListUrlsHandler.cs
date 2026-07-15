using ShortUrl.Core.Interfaces;

namespace ShortUrl.Core.Features.ListUrls;

public sealed class ListUrlsHandler(IUrlShortenerService urlShortenerService)
    : IRequestHandler<ListUrlsQuery, Result<PagedResponse<ShortUrlResponse>>>
{
    public async Task<Result<PagedResponse<ShortUrlResponse>>> Handle(
        ListUrlsQuery request,
        CancellationToken cancellationToken)
    {
        var listRequest = new ListUrlsRequest
        {
            Page = request.Page,
            PageSize = request.PageSize,
            IsActive = request.IsActive,
            IsExpired = request.IsExpired,
            SearchTerm = request.SearchTerm,
            SortBy = request.SortBy,
            Ascending = request.Ascending
        };

        return await urlShortenerService.GetUrlsAsync(listRequest, cancellationToken);
    }
}
