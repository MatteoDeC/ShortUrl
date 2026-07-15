namespace ShortUrl.Core.Features.GetOriginalUrl;

public sealed record GetOriginalUrlQuery(string ShortCode) : IRequest<Result<string>>;