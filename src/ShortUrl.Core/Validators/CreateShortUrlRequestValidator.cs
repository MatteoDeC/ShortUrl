namespace ShortUrl.Core.Validators;

using ShortUrl.Contracts.Requests;

/// <summary>
/// Validator for CreateShortUrlRequest
/// </summary>
public sealed class CreateShortUrlRequestValidator : AbstractValidator<CreateShortUrlRequest>
{
    private const int MaxUrlLength = 2048;
    private const int MinCustomAliasLength = 3;
    private const int MaxCustomAliasLength = 50;

    public CreateShortUrlRequestValidator()
    {
        RuleFor(x => x.OriginalUrl)
            .NotEmpty()
            .WithMessage("URL is required")
            .MaximumLength(MaxUrlLength)
            .WithMessage($"URL cannot exceed {MaxUrlLength} characters")
            .Must(BeAValidUrl)
            .WithMessage("URL must be a valid HTTP or HTTPS URL");

        RuleFor(x => x.CustomAlias)
            .Length(MinCustomAliasLength, MaxCustomAliasLength)
            .When(x => !string.IsNullOrWhiteSpace(x.CustomAlias))
            .WithMessage($"Custom alias must be between {MinCustomAliasLength} and {MaxCustomAliasLength} characters")
            .Matches(@"^[a-zA-Z0-9_-]+$")
            .When(x => !string.IsNullOrWhiteSpace(x.CustomAlias))
            .WithMessage("Custom alias can only contain letters, numbers, hyphens, and underscores");

        RuleFor(x => x.ExpiresInDays)
            .GreaterThan(0)
            .When(x => x.ExpiresInDays.HasValue)
            .WithMessage("Expiration days must be greater than 0")
            .LessThanOrEqualTo(3650) // ~10 years
            .When(x => x.ExpiresInDays.HasValue)
            .WithMessage("Expiration days cannot exceed 3650 (10 years)");
    }

    private static bool BeAValidUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}