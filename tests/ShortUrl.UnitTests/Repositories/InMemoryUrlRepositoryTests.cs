namespace ShortUrl.UnitTests.Repositories;

using ShortUrl.Infrastructure.Repositories;

public sealed class InMemoryUrlRepositoryTests
{
    private readonly ILogger<InMemoryUrlRepository> logger;
    private readonly InMemoryUrlRepository sut;
    private readonly Faker faker;

    public InMemoryUrlRepositoryTests()
    {
        logger = Substitute.For<ILogger<InMemoryUrlRepository>>();
        sut = new InMemoryUrlRepository(logger);
        faker = new Faker();
    }

    [Fact]
    public async Task AddAsync_ShouldAddUrl_WhenValidUrlProvided()
    {
        var url = CreateValidShortenedUrl();

        var result = await sut.AddAsync(url);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(url);

        var retrieved = await sut.GetByShortCodeAsync(url.ShortCode);
        retrieved.IsSuccess.Should().BeTrue();
        retrieved.Value.Should().Be(url);
    }

    [Fact]
    public async Task AddAsync_ShouldFail_WhenDuplicateShortCodeExists()
    {
        var url1 = CreateValidShortenedUrl("ABC123");
        var url2 = CreateValidShortenedUrl("ABC123");

        await sut.AddAsync(url1);

        var result = await sut.AddAsync(url2);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("already exists");
    }

    [Fact]
    public async Task GetByShortCodeAsync_ShouldReturnUrl_WhenExists()
    {
        var url = CreateValidShortenedUrl();
        await sut.AddAsync(url);

        var result = await sut.GetByShortCodeAsync(url.ShortCode);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(url);
    }

    [Fact]
    public async Task GetByShortCodeAsync_ShouldFail_WhenNotExists()
    {
        var result = await sut.GetByShortCodeAsync("nonexistent");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("not found");
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnUrl_WhenExists()
    {
        var url = CreateValidShortenedUrl();
        await sut.AddAsync(url);

        var result = await sut.GetByIdAsync(url.Id);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(url);
    }

    [Fact]
    public async Task ExistsAsync_ShouldReturnTrue_WhenUrlExists()
    {
        var url = CreateValidShortenedUrl();
        await sut.AddAsync(url);

        var exists = await sut.ExistsAsync(url.ShortCode);

        exists.Should().BeTrue();
    }

    [Fact]
    public async Task ExistsAsync_ShouldReturnFalse_WhenUrlNotExists()
    {
        var exists = await sut.ExistsAsync("nonexistent");

        exists.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateUrl_WhenExists()
    {
        var url = CreateValidShortenedUrl();
        await sut.AddAsync(url);

        url.RecordClick();
        url.RecordClick();

        var result = await sut.UpdateAsync(url);

        result.IsSuccess.Should().BeTrue();

        var retrieved = await sut.GetByShortCodeAsync(url.ShortCode);
        retrieved.Value.ClickCount.Should().Be(2);
    }

    [Fact]
    public async Task DeleteAsync_ShouldDeactivateUrl_WhenExists()
    {
        var url = CreateValidShortenedUrl();
        await sut.AddAsync(url);

        var result = await sut.DeleteAsync(url.ShortCode);

        result.IsSuccess.Should().BeTrue();

        var retrieved = await sut.GetByShortCodeAsync(url.ShortCode);
        retrieved.Value.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnFilteredUrls()
    {
        var activeUrl = CreateValidShortenedUrl("active1");
        var inactiveUrl = CreateValidShortenedUrl("inactive1");
        inactiveUrl.Deactivate();

        await sut.AddAsync(activeUrl);
        await sut.AddAsync(inactiveUrl);

        var allActive = await sut.GetAllAsync(isActive: true);
        var allInactive = await sut.GetAllAsync(isActive: false);

        allActive.Should().HaveCount(1);
        allActive[0].Should().Be(activeUrl);

        allInactive.Should().HaveCount(1);
        allInactive[0].Should().Be(inactiveUrl);
    }

    [Fact]
    public async Task GetPagedAsync_ShouldReturnPaginatedResults()
    {
        for (var i = 0; i < 25; i++)
        {
            var url = CreateValidShortenedUrl($"url{i:D3}");
            await sut.AddAsync(url);
        }

        var (items, totalCount) = await sut.GetPagedAsync(page: 2, pageSize: 10);

        totalCount.Should().Be(25);
        items.Should().HaveCount(10);
    }

    [Fact]
    public async Task GetCountAsync_ShouldReturnCorrectCount()
    {
        for (var i = 0; i < 5; i++)
        {
            await sut.AddAsync(CreateValidShortenedUrl($"url{i}"));
        }

        var count = await sut.GetCountAsync();

        count.Should().Be(5);
    }

    [Fact]
    public async Task GetExpiredUrlsAsync_ShouldReturnOnlyExpiredUrls()
    {
        // Crea un URL con scadenza valida (nel futuro)
        var expiredUrl = ShortenedUrl.Create(
            faker.Internet.Url(),
            "willexpire",
            null,
            DateTime.UtcNow.AddMilliseconds(100)).Value; // Scade tra 100ms

        var activeUrl = CreateValidShortenedUrl("active");

        await sut.AddAsync(expiredUrl);
        await sut.AddAsync(activeUrl);

        // Aspetta che l'URL scada
        await Task.Delay(200);

        var expired = await sut.GetExpiredUrlsAsync();

        expired.Should().HaveCount(1);
        expired[0].Should().Be(expiredUrl);
    }

    private ShortenedUrl CreateValidShortenedUrl(string? shortCode = null)
    {
        return ShortenedUrl.Create(
            faker.Internet.Url(),
            shortCode ?? faker.Random.AlphaNumeric(7),
            null,
            null).Value;
    }
}