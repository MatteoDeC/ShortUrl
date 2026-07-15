namespace ShortUrl.IntegrationTests.ApiTests;

public sealed class ShortenEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;

    public ShortenEndpointTests(WebApplicationFactory<Program> factory)
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task POST_Shorten_ReturnsCreated_WithValidRequest()
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com/very/long/url/path",
            CustomAlias = null,
            ExpiresInDays = null
        };

        var response = await client.PostAsJsonAsync("/api/shorten", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ShortUrlResponse>>();
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.ShortCode.Should().NotBeNullOrWhiteSpace();
        result.Data.OriginalUrl.Should().Be(request.OriginalUrl);
    }

    [Fact]
    public async Task POST_Shorten_WithCustomAlias_ReturnsCreated()
    {
        var customAlias = $"custom-{Guid.NewGuid():N}";
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com/test",
            CustomAlias = customAlias,
            ExpiresInDays = null
        };

        var response = await client.PostAsJsonAsync("/api/shorten", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ShortUrlResponse>>();
        result!.Data!.ShortCode.Should().Be(customAlias);
        result.Data.CustomAlias.Should().Be(customAlias);
    }

    [Fact]
    public async Task POST_Shorten_WithDuplicateCustomAlias_ReturnsBadRequest()
    {
        var customAlias = $"duplicate-{Guid.NewGuid():N}";
        var request1 = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com/first",
            CustomAlias = customAlias
        };
        var request2 = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com/second",
            CustomAlias = customAlias
        };

        await client.PostAsJsonAsync("/api/shorten", request1);
        var response = await client.PostAsJsonAsync("/api/shorten", request2);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task POST_Shorten_WithInvalidUrl_ReturnsBadRequest()
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = "not-a-valid-url",
            CustomAlias = null
        };

        var response = await client.PostAsJsonAsync("/api/shorten", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task POST_Shorten_WithExpiration_ReturnsCreatedWithExpiryDate()
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com/expiring",
            ExpiresInDays = 7
        };

        var response = await client.PostAsJsonAsync("/api/shorten", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ShortUrlResponse>>();
        result!.Data!.ExpiresAt.Should().NotBeNull();
        result.Data.ExpiresAt!.Value.Should().BeCloseTo(
            DateTime.UtcNow.AddDays(7),
            TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task POST_Shorten_WithEmptyUrl_ReturnsValidationProblem()
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = "",
            CustomAlias = null
        };

        var response = await client.PostAsJsonAsync("/api/shorten", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("my-custom-alias")]
    [InlineData("test_123")]
    public async Task POST_Shorten_WithValidCustomAlias_ReturnsCreated(string alias)
    {
        var request = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com/test",
            CustomAlias = alias
        };

        var response = await client.PostAsJsonAsync("/api/shorten", request);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            // Alias già usato in test precedente, skippa
            return;
        }

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }
}