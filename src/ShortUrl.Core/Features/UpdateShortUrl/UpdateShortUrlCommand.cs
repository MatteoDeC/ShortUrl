namespace ShortUrl.Core.Features.UpdateShortUrl;

public sealed record UpdateShortUrlCommand(string ShortCode, int? ExpiresInDays) : IRequest<Result<ShortUrlResponse>>;
