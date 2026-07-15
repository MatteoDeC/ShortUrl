namespace ShortUrl.UnitTests.Validators;

using ShortUrl.Core.Validators;

public sealed class CreateShortUrlRequestValidatorTests
{
    private readonly CreateShortUrlRequestValidator sut = new();

    [Fact]
    public async Task Validate_ShouldPass_WhenValidRequestProvided()
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com/very/long/url",
            CustomAlias = null,
            ExpiresInDays = null
        };

        var result = await sut.ValidateAsync(request);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_ShouldFail_WhenUrlIsEmpty()
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = "",
            CustomAlias = null,
            ExpiresInDays = null
        };

        var result = await sut.ValidateAsync(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateShortUrlRequest.OriginalUrl));
    }

    [Theory]
    [InlineData("not-a-url")]
    [InlineData("ftp://example.com")]
    [InlineData("javascript:alert('xss')")]
    public async Task Validate_ShouldFail_WhenUrlIsInvalid(string invalidUrl)
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = invalidUrl,
            CustomAlias = null,
            ExpiresInDays = null
        };

        var result = await sut.ValidateAsync(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateShortUrlRequest.OriginalUrl));
    }

    [Fact]
    public async Task Validate_ShouldFail_WhenCustomAliasIsTooShort()
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com",
            CustomAlias = "ab",
            ExpiresInDays = null
        };

        var result = await sut.ValidateAsync(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateShortUrlRequest.CustomAlias));
    }

    [Fact]
    public async Task Validate_ShouldFail_WhenCustomAliasContainsInvalidCharacters()
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com",
            CustomAlias = "test@alias",
            ExpiresInDays = null
        };

        var result = await sut.ValidateAsync(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateShortUrlRequest.CustomAlias));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(3651)]
    public async Task Validate_ShouldFail_WhenExpiresInDaysIsInvalid(int days)
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com",
            CustomAlias = null,
            ExpiresInDays = days
        };

        var result = await sut.ValidateAsync(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateShortUrlRequest.ExpiresInDays));
    }

    [Theory]
    [InlineData("valid-alias")]
    [InlineData("valid_alias")]
    [InlineData("ValidAlias123")]
    [InlineData("abc123")]
    public async Task Validate_ShouldPass_WhenCustomAliasIsValid(string alias)
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com",
            CustomAlias = alias,
            ExpiresInDays = null
        };

        var result = await sut.ValidateAsync(request);

        result.IsValid.Should().BeTrue();
    }
}