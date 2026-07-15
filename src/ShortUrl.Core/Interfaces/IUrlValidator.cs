namespace ShortUrl.Core.Interfaces;

/// <summary>
/// Interface for URL validation
/// </summary>
public interface IUrlValidator
{
    /// <summary>
    /// Validates a URL
    /// </summary>
    Task<Result> ValidateAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates a custom alias
    /// </summary>
    Result ValidateCustomAlias(string? customAlias);
}
