namespace ShortUrl.UnitTests.Services;

using ShortUrl.Infrastructure.Options;
using ShortUrl.Infrastructure.Services;

public sealed class Base62ShortCodeGeneratorTests
{
    private readonly ILogger<Base62ShortCodeGenerator> logger;
    private readonly IOptions<ShortCodeOptions> options;
    private readonly Base62ShortCodeGenerator sut;

    public Base62ShortCodeGeneratorTests()
    {
        logger = Substitute.For<ILogger<Base62ShortCodeGenerator>>();
        options = Options.Create(new ShortCodeOptions { Length = 7 });
        sut = new Base62ShortCodeGenerator(logger, options);
    }

    [Fact]
    public async Task GenerateAsync_ShouldReturnValidShortCode()
    {
        var result = await sut.GenerateAsync();

        result.Should().NotBeNullOrWhiteSpace();
        result.Should().HaveLength(7);
        result.Should().MatchRegex("^[a-zA-Z0-9]+$");
    }

    [Fact]
    public async Task GenerateAsync_ShouldGenerateUniqueCodesSequentially()
    {
        var codes = new HashSet<string>();
        for (var i = 0; i < 100; i++)
        {
            var code = await sut.GenerateAsync();
            codes.Add(code);
        }

        codes.Should().HaveCount(100);
    }

    [Fact]
    public async Task GenerateAsync_ShouldBeThreadSafe()
    {
        var tasks = new List<Task<string>>();

        for (var i = 0; i < 1000; i++)
        {
            tasks.Add(sut.GenerateAsync());
        }

        var results = await Task.WhenAll(tasks);
        var uniqueCodes = results.Distinct().Count();

        uniqueCodes.Should().Be(1000);
    }

    [Theory]
    [InlineData("abc123")]
    [InlineData("TEST-url")]
    [InlineData("my_link")]
    [InlineData("ABC123")]
    public void IsValidCustomCode_ShouldReturnTrue_ForValidCodes(string code)
    {
        var result = sut.IsValidCustomCode(code);

        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("abc@123")]
    [InlineData("test url")]
    public void IsValidCustomCode_ShouldReturnFalse_ForInvalidCodes(string? code)
    {
        var result = sut.IsValidCustomCode(code!);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task GenerateAsync_WithCustomLength_ShouldRespectConfiguredLength()
    {
        var customOptions = Options.Create(new ShortCodeOptions { Length = 10 });
        var generator = new Base62ShortCodeGenerator(logger, customOptions);

        var result = await generator.GenerateAsync();

        result.Should().HaveLength(10);
    }
}