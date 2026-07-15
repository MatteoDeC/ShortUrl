namespace ShortUrl.UnitTests.Validators;

using ShortUrl.Core.Validators;

public sealed class ListUrlsRequestValidatorTests
{
    private readonly ListUrlsRequestValidator sut = new();

    [Fact]
    public async Task Validate_ShouldPass_WhenValidRequestProvided()
    {
        var request = new ListUrlsRequest
        {
            Page = 1,
            PageSize = 10,
            SortBy = "CreatedAt"
        };

        var result = await sut.ValidateAsync(request);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Validate_ShouldFail_WhenPageIsInvalid(int page)
    {
        var request = new ListUrlsRequest
        {
            Page = page,
            PageSize = 10
        };

        var result = await sut.ValidateAsync(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(ListUrlsRequest.Page));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task Validate_ShouldFail_WhenPageSizeIsInvalid(int pageSize)
    {
        var request = new ListUrlsRequest
        {
            Page = 1,
            PageSize = pageSize
        };

        var result = await sut.ValidateAsync(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(ListUrlsRequest.PageSize));
    }

    [Theory]
    [InlineData("InvalidField")]
    [InlineData("Unknown")]
    public async Task Validate_ShouldFail_WhenSortByIsInvalid(string sortBy)
    {
        var request = new ListUrlsRequest
        {
            Page = 1,
            PageSize = 10,
            SortBy = sortBy
        };

        var result = await sut.ValidateAsync(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(ListUrlsRequest.SortBy));
    }
}