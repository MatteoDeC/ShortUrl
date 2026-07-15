namespace ShortUrl.Infrastructure.Services;

using System.Security.Cryptography;
using System.Text;
using ShortUrl.Infrastructure.Options;

public sealed class HashBasedShortCodeGenerator : IShortCodeGenerator
{
    private const int MaxRetries = 5;
    private readonly ILogger<HashBasedShortCodeGenerator> logger;
    private readonly IOptions<ShortCodeOptions> options;
    private readonly IUrlRepository repository;

    public HashBasedShortCodeGenerator(
        ILogger<HashBasedShortCodeGenerator> logger,
        IOptions<ShortCodeOptions> options,
        IUrlRepository repository)
    {
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task<string> GenerateAsync(CancellationToken cancellationToken = default)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var attempts = 0;

        while (attempts < MaxRetries)
        {
            var input = $"{timestamp}{attempts}{Guid.NewGuid()}";
            var hash = ComputeHash(input);
            var shortCode = hash[..options.Value.Length];

            if (!await repository.ExistsAsync(shortCode, cancellationToken))
            {
                logger.LogDebug("Generated unique short code: {ShortCode} (attempts: {Attempts})", shortCode, attempts + 1);
                return shortCode;
            }

            attempts++;
            logger.LogWarning("Collision detected for short code: {ShortCode}, retrying...", shortCode);
        }

        throw new InvalidOperationException($"Failed to generate unique short code after {MaxRetries} attempts");
    }

    public bool IsValidCustomCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        if (code.Length < 3 || code.Length > 50)
        {
            return false;
        }

        return code.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_');
    }

    private static string ComputeHash(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        var hash = SHA256.HashData(bytes);
        return Convert.ToBase64String(hash)
            .Replace("+", "", StringComparison.Ordinal)
            .Replace("/", "", StringComparison.Ordinal)
            .Replace("=", "", StringComparison.Ordinal)
            .ToUpperInvariant();
    }
}