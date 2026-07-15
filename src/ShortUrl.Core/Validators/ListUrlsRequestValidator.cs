namespace ShortUrl.Core.Validators;

using ShortUrl.Contracts.Requests;

/// <summary>
/// Validator for ListUrlsRequest
/// </summary>
public sealed class ListUrlsRequestValidator : AbstractValidator<ListUrlsRequest>
{
    private static readonly string[] ValidSortFields =
    {
        "CreatedAt", "ClickCount", "ShortCode", "LastAccessedAt"
    };

    public ListUrlsRequestValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThan(0)
            .WithMessage("Page must be greater than 0");

        RuleFor(x => x.PageSize)
            .GreaterThan(0)
            .WithMessage("Page size must be greater than 0")
            .LessThanOrEqualTo(100)
            .WithMessage("Page size cannot exceed 100");

        RuleFor(x => x.SortBy)
            .Must(x => ValidSortFields.Contains(x, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Sort field must be one of: {string.Join(", ", ValidSortFields)}");

        RuleFor(x => x.SearchTerm)
            .MaximumLength(100)
            .When(x => !string.IsNullOrWhiteSpace(x.SearchTerm))
            .WithMessage("Search term cannot exceed 100 characters");
    }
}