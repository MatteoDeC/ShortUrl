namespace ShortUrl.IntegrationTests.ApiTests;

public sealed class UrlInfoEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;

    public UrlInfoEndpointTests(WebApplicationFactory<Program> factory)
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task GET_UrlInfo_ReturnsUrlDetails()
    {
        var originalUrl = "https://example.com/info-test";
        var createRequest = new CreateShortUrlRequest
        {
            OriginalUrl = originalUrl
        };

        var createResponse = await client.PostAsJsonAsync("/api/shorten", createRequest);
        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ShortUrlResponse>>();
        var shortCode = createResult!.Data!.ShortCode;

        var response = await client.GetAsync($"/api/urls/{shortCode}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ShortUrlResponse>>();
        result!.Data.Should().NotBeNull();
        result.Data!.OriginalUrl.Should().Be(originalUrl);
        result.Data.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task GET_UrlInfo_NonExistent_ReturnsNotFound()
    {
        var response = await client.GetAsync("/api/urls/nonexistent");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GET_Statistics_ReturnsCorrectStats()
    {
        var createRequest = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com/stats-test"
        };

        var createResponse = await client.PostAsJsonAsync("/api/shorten", createRequest);
        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ShortUrlResponse>>();
        var shortCode = createResult!.Data!.ShortCode;

        var response = await client.GetAsync($"/api/urls/{shortCode}/stats");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<UrlStatisticsResponse>>();
        result!.Data.Should().NotBeNull();
        result.Data!.ShortCode.Should().Be(shortCode);
        result.Data.ClickCount.Should().Be(0);
        result.Data.IsExpired.Should().BeFalse();
    }

    [Fact]
    public async Task DELETE_Url_DeactivatesUrl()
    {
        var createRequest = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com/delete-test"
        };

        var createResponse = await client.PostAsJsonAsync("/api/shorten", createRequest);
        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ShortUrlResponse>>();
        var shortCode = createResult!.Data!.ShortCode;

        var deleteResponse = await client.DeleteAsync($"/api/urls/{shortCode}");

        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var infoResponse = await client.GetAsync($"/api/urls/{shortCode}");
        var infoResult = await infoResponse.Content.ReadFromJsonAsync<ApiResponse<ShortUrlResponse>>();
        infoResult!.Data!.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task DELETE_NonExistentUrl_ReturnsNotFound()
    {
        var response = await client.DeleteAsync("/api/urls/nonexistent");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}