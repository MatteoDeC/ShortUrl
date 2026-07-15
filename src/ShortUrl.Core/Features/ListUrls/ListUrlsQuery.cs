namespace ShortUrl.Core.Features.ListUrls;

public sealed record ListUrlsQuery(
    int Page,
    int PageSize,
    bool? IsActive,
    bool? IsExpired,
    string? SearchTerm,
    string SortBy,
    bool Ascending) : IRequest<Result<PagedResponse<ShortUrlResponse>>>;