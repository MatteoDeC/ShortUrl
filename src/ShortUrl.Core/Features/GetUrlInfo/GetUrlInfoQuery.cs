namespace ShortUrl.Core.Features.GetUrlInfo;

public sealed record GetUrlInfoQuery(string ShortCode) : IRequest<Result<ShortUrlResponse>>;