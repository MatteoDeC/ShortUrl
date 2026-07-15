namespace ShortUrl.Core.Features.GetClickTimeline;

public sealed record GetClickTimelineQuery(string ShortCode, int Days = 30)
    : IRequest<Result<ClickTimelineResponse>>;
