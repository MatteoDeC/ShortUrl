namespace ShortUrl.Infrastructure.Services;

using ShortUrl.Infrastructure.Options;

/// <summary>
/// Generates short codes using Base62 encoding with an incrementing counter
/// </summary>
public sealed class Base62ShortCodeGenerator : IShortCodeGenerator
{
    private const string Base62Chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
    private const int MinLength = 6;
    private const int MaxLength = 10;

    private readonly ILogger<Base62ShortCodeGenerator> logger;
    private readonly IOptions<ShortCodeOptions> options;
    private long counter;

    public Base62ShortCodeGenerator(
        ILogger<Base62ShortCodeGenerator> logger,
        IOptions<ShortCodeOptions> options)
    {
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        counter = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    public Task<string> GenerateAsync(CancellationToken cancellationToken = default)
    {
        var value = Interlocked.Increment(ref counter);
        var encoded = EncodeBase62(value);
        var targetLength = options.Value.Length;

        if (encoded.Length < targetLength)
        {
            encoded = PadWithRandom(encoded, targetLength);
        }

        logger.LogDebug("Generated short code: {ShortCode}", encoded);
        return Task.FromResult(encoded);
    }

    public bool IsValidCustomCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        if (code.Length < MinLength || code.Length > MaxLength)
        {
            return false;
        }

        return code.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_');
    }

    private static string EncodeBase62(long value)
    {
        if (value == 0)
        {
            return Base62Chars[0].ToString();
        }

        var result = new System.Text.StringBuilder();
        while (value > 0)
        {
            var remainder = (int)(value % 62);
            result.Insert(0, Base62Chars[remainder]);
            value /= 62;
        }

        return result.ToString();
    }

    private static string PadWithRandom(string code, int targetLength)
    {
        var padding = targetLength - code.Length;
        var padChars = new char[padding];

        for (var i = 0; i < padding; i++)
        {
#pragma warning disable CA5394 // Random.Shared is appropriate for non-security-sensitive short code padding
            padChars[i] = Base62Chars[Random.Shared.Next(Base62Chars.Length)];
#pragma warning restore CA5394
        }

        return code + new string(padChars);
    }
}