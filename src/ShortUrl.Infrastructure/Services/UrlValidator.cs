namespace ShortUrl.Infrastructure.Services;

using ShortUrl.Core.ValueObjects;
using ShortUrl.Infrastructure.Options;

/// <summary>
/// Service for validating URLs and custom aliases
/// </summary>
public sealed class UrlValidator : IUrlValidator
{
    private readonly ILogger<UrlValidator> logger;
    private readonly IOptions<ShortCodeOptions> options;

    public UrlValidator(
        ILogger<UrlValidator> logger,
        IOptions<ShortCodeOptions> options)
    {
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public Task<Result> ValidateAsync(string url, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return Task.FromResult(Result.Failure("URL cannot be empty"));
        }

        var metadataResult = UrlMetadata.Create(url);
        if (metadataResult.IsFailure)
        {
            logger.LogWarning("URL validation failed: {Error}", metadataResult.Error);
            return Task.FromResult(Result.Failure(metadataResult.Error));
        }

        logger.LogDebug("URL validated successfully: {Url}", url);
        return Task.FromResult(Result.Success());
    }

    public Result ValidateCustomAlias(string? customAlias)
    {
        if (string.IsNullOrWhiteSpace(customAlias))
        {
            return Result.Success();
        }

        if (customAlias.Length < options.Value.MinCustomAliasLength)
        {
            return Result.Failure($"Custom alias must be at least {options.Value.MinCustomAliasLength} characters long");
        }

        if (customAlias.Length > options.Value.MaxCustomAliasLength)
        {
            return Result.Failure($"Custom alias cannot exceed {options.Value.MaxCustomAliasLength} characters");
        }

        if (!customAlias.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'))
        {
            return Result.Failure("Custom alias can only contain letters, numbers, hyphens, and underscores");
        }

        var reservedWords = new[] { "api", "health", "admin", "swagger", "docs" };
        if (reservedWords.Any(w => string.Equals(w, customAlias, StringComparison.OrdinalIgnoreCase)))
        {
            return Result.Failure($"'{customAlias}' is a reserved word and cannot be used as a custom alias");
        }

        logger.LogDebug("Custom alias validated successfully: {Alias}", customAlias);
        return Result.Success();
    }
}