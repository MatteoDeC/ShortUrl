namespace ShortUrl.Core.Interfaces;

/// <summary>
/// Interface for generating short codes
/// </summary>
public interface IShortCodeGenerator
{
    /// <summary>
    /// Generates a unique short code
    /// </summary>
    Task<string> GenerateAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates a custom short code
    /// </summary>
    bool IsValidCustomCode(string code);
}
