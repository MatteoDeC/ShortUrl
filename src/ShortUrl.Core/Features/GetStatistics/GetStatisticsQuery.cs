namespace ShortUrl.Core.Features.GetStatistics;

public sealed record GetStatisticsQuery(string ShortCode) : IRequest<Result<UrlStatisticsResponse>>;