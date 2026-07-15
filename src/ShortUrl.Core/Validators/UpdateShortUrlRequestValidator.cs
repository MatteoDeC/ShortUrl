namespace ShortUrl.Core.Validators;

using ShortUrl.Contracts.Requests;

/// <summary>
/// Validator for UpdateShortUrlRequest
/// </summary>
public sealed class UpdateShortUrlRequestValidator : AbstractValidator<UpdateShortUrlRequest>
{
    public UpdateShortUrlRequestValidator()
    {
        RuleFor(x => x.ExpiresInDays)
            .GreaterThan(0)
            .When(x => x.ExpiresInDays.HasValue)
            .WithMessage("Expiration days must be greater than 0")
            .LessThanOrEqualTo(3650)
            .When(x => x.ExpiresInDays.HasValue)
            .WithMessage("Expiration days cannot exceed 3650 (10 years)");
    }
}