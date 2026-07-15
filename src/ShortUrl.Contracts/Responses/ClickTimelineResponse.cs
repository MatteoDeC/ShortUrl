namespace ShortUrl.Contracts.Responses;

public sealed record ClickTimelineResponse
{
    public required string ShortCode { get; init; }
    public required int TotalClicks { get; init; }
    public required int HumanClicks { get; init; }
    public required int BotClicks { get; init; }
    public required IReadOnlyList<DailyClickCount> Timeline { get; init; }
    public required IReadOnlyList<string> TopReferrers { get; init; }
}

public sealed record DailyClickCount
{
    public required DateOnly Date { get; init; }
    public required int Clicks { get; init; }
}
