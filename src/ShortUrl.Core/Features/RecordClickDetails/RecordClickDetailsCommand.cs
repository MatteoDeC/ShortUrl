namespace ShortUrl.Core.Features.RecordClickDetails;

public sealed record RecordClickDetailsCommand(
    string ShortCode,
    string? UserAgent,
    string? Referrer) : IRequest<Result>;
