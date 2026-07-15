namespace ShortUrl.Core.Features.DeleteShortUrl;

public sealed record DeleteShortUrlCommand(string ShortCode) : IRequest<Result>;