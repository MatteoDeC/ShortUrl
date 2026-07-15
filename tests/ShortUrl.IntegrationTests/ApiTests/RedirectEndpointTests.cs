namespace ShortUrl.IntegrationTests.ApiTests;

public sealed class RedirectEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;

    public RedirectEndpointTests(WebApplicationFactory<Program> factory)
    {
        client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    [Fact]
    public async Task GET_ShortCode_RedirectsToOriginalUrl()
    {
        var originalUrl = "https://example.com/test-redirect";
        var createRequest = new CreateShortUrlRequest
        {
            OriginalUrl = originalUrl
        };

        var createResponse = await client.PostAsJsonAsync("/api/shorten", createRequest);
        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ShortUrlResponse>>();
        var shortCode = createResult!.Data!.ShortCode;

        var response = await client.GetAsync($"/{shortCode}");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location!.ToString().Should().Be(originalUrl);
    }

    [Fact]
    public async Task GET_NonExistentShortCode_ReturnsNotFound()
    {
        var response = await client.GetAsync("/nonexistent123");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GET_ShortCode_IncrementsClickCount()
    {
        var createRequest = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com/click-tracking"
        };

        var createResponse = await client.PostAsJsonAsync("/api/shorten", createRequest);
        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ShortUrlResponse>>();
        var shortCode = createResult!.Data!.ShortCode;

        await client.GetAsync($"/{shortCode}");
        await client.GetAsync($"/{shortCode}");
        await client.GetAsync($"/{shortCode}");

        var statsResponse = await client.GetAsync($"/api/urls/{shortCode}/stats");
        var statsResult = await statsResponse.Content.ReadFromJsonAsync<ApiResponse<UrlStatisticsResponse>>();

        statsResult!.Data!.ClickCount.Should().Be(3);
    }

    [Fact]
    public async Task GET_InactiveShortCode_ReturnsGone()
    {
        var createRequest = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com/to-be-deleted"
        };

        var createResponse = await client.PostAsJsonAsync("/api/shorten", createRequest);
        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ShortUrlResponse>>();
        var shortCode = createResult!.Data!.ShortCode;

        await client.DeleteAsync($"/api/urls/{shortCode}");

        var response = await client.GetAsync($"/{shortCode}");

        response.StatusCode.Should().Be(HttpStatusCode.Gone);
    }
}