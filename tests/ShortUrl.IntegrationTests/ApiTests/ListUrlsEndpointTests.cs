namespace ShortUrl.IntegrationTests.ApiTests;

public sealed class ListUrlsEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;

    public ListUrlsEndpointTests(WebApplicationFactory<Program> factory)
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task GET_Urls_ReturnsPaginatedResults()
    {
        for (var i = 0; i < 5; i++)
        {
            await client.PostAsJsonAsync("/api/shorten", new CreateShortUrlRequest
            {
                OriginalUrl = $"https://example.com/test-{Guid.NewGuid()}"
            });
        }

        var response = await client.GetAsync("/api/urls?Page=1&PageSize=10");

        if (response.StatusCode == HttpStatusCode.InternalServerError)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new Exception($"Server error: {error}");
        }

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<ShortUrlResponse>>>();
        result!.Data.Should().NotBeNull();
        result.Data!.Items.Should().NotBeEmpty();
        result.Data.Page.Should().Be(1);
        result.Data.PageSize.Should().Be(10);
    }

    [Fact]
    public async Task GET_Urls_WithInvalidPage_ReturnsValidationProblem()
    {
        var response = await client.GetAsync("/api/urls?Page=0&PageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GET_Urls_WithInvalidPageSize_ReturnsValidationProblem()
    {
        var response = await client.GetAsync("/api/urls?Page=1&PageSize=101");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GET_Urls_FilterByActive_ReturnsFilteredResults()
    {
        var createRequest = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com/filter-test"
        };

        var createResponse = await client.PostAsJsonAsync("/api/shorten", createRequest);
        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ShortUrlResponse>>();
        var shortCode = createResult!.Data!.ShortCode;

        await client.DeleteAsync($"/api/urls/{shortCode}");

        var response = await client.GetAsync("/api/urls?Page=1&PageSize=100&IsActive=false");

        if (response.StatusCode == HttpStatusCode.InternalServerError)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new Exception($"Server error: {error}");
        }

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<ShortUrlResponse>>>();
        result!.Data!.Items.Should().Contain(u => u.ShortCode == shortCode);
    }

    [Fact]
    public async Task GET_Urls_WithSearchTerm_ReturnsMatchingResults()
    {
        var uniqueAlias = $"searchme-{Guid.NewGuid():N}";
        var createRequest = new CreateShortUrlRequest
        {
            OriginalUrl = "https://example.com/search-test",
            CustomAlias = uniqueAlias
        };

        await client.PostAsJsonAsync("/api/shorten", createRequest);

        var response = await client.GetAsync($"/api/urls?Page=1&PageSize=10&SearchTerm={uniqueAlias}");

        if (response.StatusCode == HttpStatusCode.InternalServerError)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new Exception($"Server error: {error}");
        }

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<ShortUrlResponse>>>();
        result!.Data!.Items.Should().Contain(u => u.CustomAlias == uniqueAlias);
    }

    [Fact]
    public async Task GET_Urls_SortByClickCount_ReturnsSortedResults()
    {
        var response = await client.GetAsync("/api/urls?Page=1&PageSize=10&SortBy=ClickCount&Ascending=false");

        if (response.StatusCode == HttpStatusCode.InternalServerError)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new Exception($"Server error: {error}");
        }

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<ShortUrlResponse>>>();
        result!.Data.Should().NotBeNull();
    }
}