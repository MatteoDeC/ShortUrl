namespace ShortUrl.Core.Features.CreateShortUrl;

public sealed record CreateShortUrlCommand(
    string OriginalUrl,
    string? CustomAlias,
    int? ExpiresInDays) : IRequest<Result<ShortUrlResponse>>;