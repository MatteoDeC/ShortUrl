namespace ShortUrl.Infrastructure.Services;

using ShortUrl.Core.Entities;
using ShortUrl.Core.Interfaces;
using ShortUrl.Infrastructure.Options;

public sealed class UrlShortenerService : IUrlShortenerService
{
    private readonly IUrlRepository repository;
    private readonly IUrlClickRepository clickRepository;
    private readonly IShortCodeGenerator codeGenerator;
    private readonly IUrlValidator urlValidator;
    private readonly ICacheService cacheService;
    private readonly IOptions<ShortCodeOptions> options;
    private readonly IHttpContextAccessor httpContextAccessor;
    private readonly ILogger<UrlShortenerService> logger;

    public UrlShortenerService(
        IUrlRepository repository,
        IUrlClickRepository clickRepository,
        IShortCodeGenerator codeGenerator,
        IUrlValidator urlValidator,
        ICacheService cacheService,
        IOptions<ShortCodeOptions> options,
        IHttpContextAccessor httpContextAccessor,
        ILogger<UrlShortenerService> logger)
    {
        this.repository = repository ?? throw new ArgumentNullException(nameof(repository));
        this.clickRepository = clickRepository ?? throw new ArgumentNullException(nameof(clickRepository));
        this.codeGenerator = codeGenerator ?? throw new ArgumentNullException(nameof(codeGenerator));
        this.urlValidator = urlValidator ?? throw new ArgumentNullException(nameof(urlValidator));
        this.cacheService = cacheService ?? throw new ArgumentNullException(nameof(cacheService));
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Resolves the public base URL used to build short links: the explicitly configured
    /// <c>UrlShortener:BaseUrl</c> takes precedence (production/reverse-proxy scenarios); otherwise
    /// it is derived from the current request's scheme and host, so local development works
    /// regardless of which port/profile (http/https) the app was launched with.
    /// </summary>
    private string ResolveBaseUrl()
    {
        if (!string.IsNullOrWhiteSpace(options.Value.BaseUrl))
            return options.Value.BaseUrl.TrimEnd('/');

        var request = httpContextAccessor.HttpContext?.Request;
        return request is not null
            ? $"{request.Scheme}://{request.Host}"
            : string.Empty;
    }

    public async Task<Result<ShortUrlResponse>> CreateShortUrlAsync(
        CreateShortUrlRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var urlValidation = await urlValidator.ValidateAsync(request.OriginalUrl, cancellationToken);
        if (urlValidation.IsFailure)
        {
            logger.LogWarning("URL validation failed: {Error}", urlValidation.Error);
            return Result.Failure<ShortUrlResponse>(urlValidation.Error);
        }

        if (!string.IsNullOrWhiteSpace(request.CustomAlias))
        {
            var aliasValidation = urlValidator.ValidateCustomAlias(request.CustomAlias);
            if (aliasValidation.IsFailure)
            {
                logger.LogWarning("Custom alias validation failed: {Error}", aliasValidation.Error);
                return Result.Failure<ShortUrlResponse>(aliasValidation.Error);
            }

            if (await repository.ExistsAsync(request.CustomAlias, cancellationToken))
            {
                logger.LogWarning("Custom alias already exists: {Alias}", request.CustomAlias);
                return Result.Failure<ShortUrlResponse>($"Custom alias '{request.CustomAlias}' is already taken");
            }
        }

        var shortCode = !string.IsNullOrWhiteSpace(request.CustomAlias)
            ? request.CustomAlias
            : await codeGenerator.GenerateAsync(cancellationToken);

        DateTime? expiresAt = null;
        if (request.ExpiresInDays.HasValue)
        {
            expiresAt = DateTime.UtcNow.AddDays(request.ExpiresInDays.Value);
        }
        else if (options.Value.DefaultExpirationDays.HasValue)
        {
            expiresAt = DateTime.UtcNow.AddDays(options.Value.DefaultExpirationDays.Value);
        }

        var entityResult = ShortenedUrl.Create(
            request.OriginalUrl,
            shortCode,
            request.CustomAlias,
            expiresAt);

        if (entityResult.IsFailure)
        {
            logger.LogError("Failed to create ShortenedUrl entity: {Error}", entityResult.Error);
            return Result.Failure<ShortUrlResponse>(entityResult.Error);
        }

        var addResult = await repository.AddAsync(entityResult.Value, cancellationToken);
        if (addResult.IsFailure)
        {
            logger.LogError("Failed to add URL to repository: {Error}", addResult.Error);
            return Result.Failure<ShortUrlResponse>(addResult.Error);
        }

        var url = addResult.Value;
        logger.LogInformation("Created short URL: {ShortCode} -> {OriginalUrl}", url.ShortCode, url.OriginalUrl);

        var response = new ShortUrlResponse
        {
            Id = url.Id,
            ShortCode = url.ShortCode,
            ShortUrl = $"{ResolveBaseUrl()}/{url.ShortCode}",
            OriginalUrl = url.OriginalUrl,
            CustomAlias = url.CustomAlias,
            CreatedAt = url.CreatedAt,
            ExpiresAt = url.ExpiresAt,
            IsActive = url.IsActive,
            ClickCount = url.ClickCount
        };

        return Result.Success(response);
    }

    public async Task<Result<string>> GetOriginalUrlAsync(
        string shortCode,
        CancellationToken cancellationToken = default)
    {
        var cachedUrl = await cacheService.GetAsync<string>($"url:{shortCode}", cancellationToken);
        if (cachedUrl is not null)
        {
            logger.LogDebug("Retrieved original URL from cache: {ShortCode}", shortCode);

            var urlResult = await repository.GetByShortCodeAsync(shortCode, cancellationToken);
            if (urlResult.IsSuccess && urlResult.Value.IsActive && !urlResult.Value.IsExpired())
            {
                urlResult.Value.RecordClick();
                await repository.UpdateAsync(urlResult.Value, cancellationToken);
            }

            return Result.Success(cachedUrl);
        }

        var result = await repository.GetByShortCodeAsync(shortCode, cancellationToken);
        if (result.IsFailure)
        {
            logger.LogWarning("URL not found: {ShortCode}", shortCode);
            return Result.Failure<string>($"URL with short code '{shortCode}' not found");
        }

        var url = result.Value;

        if (!url.IsActive)
        {
            logger.LogWarning("Attempted to access inactive URL: {ShortCode}", shortCode);
            return Result.Failure<string>($"URL with short code '{shortCode}' is no longer active");
        }

        if (url.IsExpired())
        {
            logger.LogWarning("Attempted to access expired URL: {ShortCode}", shortCode);
            return Result.Failure<string>($"URL with short code '{shortCode}' has expired");
        }

        url.RecordClick();
        await repository.UpdateAsync(url, cancellationToken);

        await cacheService.SetAsync($"url:{shortCode}", url.OriginalUrl, cancellationToken: cancellationToken);

        logger.LogInformation("Redirecting {ShortCode} -> {OriginalUrl} (clicks: {Clicks})",
            shortCode, url.OriginalUrl, url.ClickCount);

        return Result.Success(url.OriginalUrl);
    }

    public async Task<Result<ShortUrlResponse>> GetUrlInfoAsync(
        string shortCode,
        CancellationToken cancellationToken = default)
    {
        var result = await repository.GetByShortCodeAsync(shortCode, cancellationToken);
        if (result.IsFailure)
        {
            return Result.Failure<ShortUrlResponse>(result.Error);
        }

        var url = result.Value;
        var response = new ShortUrlResponse
        {
            Id = url.Id,
            ShortCode = url.ShortCode,
            ShortUrl = $"{ResolveBaseUrl()}/{url.ShortCode}",
            OriginalUrl = url.OriginalUrl,
            CustomAlias = url.CustomAlias,
            CreatedAt = url.CreatedAt,
            ExpiresAt = url.ExpiresAt,
            IsActive = url.IsActive,
            ClickCount = url.ClickCount
        };

        return Result.Success(response);
    }

    public async Task<Result<UrlStatisticsResponse>> GetStatisticsAsync(
        string shortCode,
        CancellationToken cancellationToken = default)
    {
        var result = await repository.GetByShortCodeAsync(shortCode, cancellationToken);
        if (result.IsFailure)
        {
            return Result.Failure<UrlStatisticsResponse>(result.Error);
        }

        var url = result.Value;
        var daysSinceCreation = (int)(DateTime.UtcNow - url.CreatedAt).TotalDays;
        var avgClicksPerDay = daysSinceCreation > 0 ? (double)url.ClickCount / daysSinceCreation : url.ClickCount;

        var response = new UrlStatisticsResponse
        {
            ShortCode = url.ShortCode,
            OriginalUrl = url.OriginalUrl,
            ClickCount = url.ClickCount,
            CreatedAt = url.CreatedAt,
            LastAccessedAt = url.LastAccessedAt,
            DaysSinceCreation = daysSinceCreation,
            AverageClicksPerDay = Math.Round(avgClicksPerDay, 2),
            IsExpired = url.IsExpired(),
            ExpiresAt = url.ExpiresAt
        };

        return Result.Success(response);
    }

    public async Task<Result> DeleteShortUrlAsync(
        string shortCode,
        CancellationToken cancellationToken = default)
    {
        var result = await repository.DeleteAsync(shortCode, cancellationToken);
        if (result.IsFailure)
        {
            return result;
        }

        await cacheService.RemoveAsync($"url:{shortCode}", cancellationToken);

        logger.LogInformation("Deleted short URL: {ShortCode}", shortCode);
        return Result.Success();
    }

    public async Task<Result<PagedResponse<ShortUrlResponse>>> GetUrlsAsync(
        ListUrlsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (items, totalCount) = await repository.GetPagedAsync(
            request.Page,
            request.PageSize,
            request.IsActive,
            request.IsExpired,
            request.SearchTerm,
            request.SortBy,
            request.Ascending,
            cancellationToken);

        var responses = items.Select(url => new ShortUrlResponse
        {
            Id = url.Id,
            ShortCode = url.ShortCode,
            ShortUrl = $"{ResolveBaseUrl()}/{url.ShortCode}",
            OriginalUrl = url.OriginalUrl,
            CustomAlias = url.CustomAlias,
            CreatedAt = url.CreatedAt,
            ExpiresAt = url.ExpiresAt,
            IsActive = url.IsActive,
            ClickCount = url.ClickCount
        }).ToList();

        var totalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize);

        var pagedResponse = new PagedResponse<ShortUrlResponse>
        {
            Items = responses,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasNextPage = request.Page < totalPages,
            HasPreviousPage = request.Page > 1
        };

        return Result.Success(pagedResponse);
    }

    public async Task<Result<ShortUrlResponse>> UpdateShortUrlAsync(
        string shortCode,
        UpdateShortUrlRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var result = await repository.GetByShortCodeAsync(shortCode, cancellationToken);
        if (result.IsFailure)
            return Result.Failure<ShortUrlResponse>(result.Error);

        var url = result.Value;

        DateTime? newExpiresAt = request.ExpiresInDays.HasValue
            ? DateTime.UtcNow.AddDays(request.ExpiresInDays.Value)
            : null;

        var updateResult = url.UpdateExpiration(newExpiresAt);
        if (updateResult.IsFailure)
            return Result.Failure<ShortUrlResponse>(updateResult.Error);

        var saveResult = await repository.UpdateAsync(url, cancellationToken);
        if (saveResult.IsFailure)
            return Result.Failure<ShortUrlResponse>(saveResult.Error);

        await cacheService.RemoveAsync($"url:{shortCode}", cancellationToken);

        logger.LogInformation("Updated expiration for {ShortCode}: {ExpiresAt}", shortCode, url.ExpiresAt);

        return Result.Success(new ShortUrlResponse
        {
            Id = url.Id,
            ShortCode = url.ShortCode,
            ShortUrl = $"{ResolveBaseUrl()}/{url.ShortCode}",
            OriginalUrl = url.OriginalUrl,
            CustomAlias = url.CustomAlias,
            CreatedAt = url.CreatedAt,
            ExpiresAt = url.ExpiresAt,
            IsActive = url.IsActive,
            ClickCount = url.ClickCount
        });
    }

    public async Task<Result> RecordClickDetailsAsync(
        string shortCode,
        string? userAgent,
        string? referrer,
        CancellationToken cancellationToken = default)
    {
        if (!options.Value.EnableAnalytics)
            return Result.Success();

        var record = UrlClickRecord.Create(shortCode, userAgent, referrer);
        await clickRepository.AddAsync(record, cancellationToken);
        return Result.Success();
    }

    public async Task<Result<ClickTimelineResponse>> GetClickTimelineAsync(
        string shortCode,
        int days = 30,
        CancellationToken cancellationToken = default)
    {
        if (!options.Value.EnableAnalytics)
            return Result.Failure<ClickTimelineResponse>("Analytics are disabled");

        var infoResult = await repository.GetByShortCodeAsync(shortCode, cancellationToken);
        if (infoResult.IsFailure)
            return Result.Failure<ClickTimelineResponse>(infoResult.Error);

        var records = await clickRepository.GetByShortCodeAsync(shortCode, cancellationToken);

        var cutoff = DateTime.UtcNow.AddDays(-days);
        var relevant = records.Where(r => r.ClickedAt >= cutoff).ToList();

        var timeline = relevant
            .GroupBy(r => DateOnly.FromDateTime(r.ClickedAt))
            .OrderBy(g => g.Key)
            .Select(g => new DailyClickCount { Date = g.Key, Clicks = g.Count() })
            .ToList();

        var topReferrers = relevant
            .Where(r => !string.IsNullOrWhiteSpace(r.Referrer) && !r.IsBot)
            .GroupBy(r => r.Referrer!)
            .OrderByDescending(g => g.Count())
            .Take(5)
            .Select(g => g.Key)
            .ToList();

        var response = new ClickTimelineResponse
        {
            ShortCode = shortCode,
            TotalClicks = relevant.Count,
            HumanClicks = relevant.Count(r => !r.IsBot),
            BotClicks = relevant.Count(r => r.IsBot),
            Timeline = timeline,
            TopReferrers = topReferrers
        };

        return Result.Success(response);
    }
}