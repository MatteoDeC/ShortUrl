namespace ShortUrl.Infrastructure.BackgroundServices;

using Microsoft.Extensions.Hosting;

public sealed class ExpirationCleanupService : BackgroundService
{
    private readonly ILogger<ExpirationCleanupService> logger;
    private readonly IServiceProvider serviceProvider;
    private readonly TimeSpan interval;

    public ExpirationCleanupService(
        ILogger<ExpirationCleanupService> logger,
        IServiceProvider serviceProvider,
        IConfiguration configuration)
    {
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));

        var intervalMinutes = configuration.GetValue<int>("BackgroundServices:ExpirationCleanup:IntervalMinutes", 30);
        interval = TimeSpan.FromMinutes(intervalMinutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Expiration Cleanup Service started. Running every {Interval} minutes", interval.TotalMinutes);

        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);

        using var timer = new PeriodicTimer(interval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await CleanupExpiredUrlsAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException ex)
        {
            logger.LogInformation(ex, "Expiration Cleanup Service is stopping");
        }
    }

    private async Task CleanupExpiredUrlsAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = serviceProvider.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IUrlRepository>();

            var expiredUrls = await repository.GetExpiredUrlsAsync(cancellationToken);

            if (expiredUrls.Count == 0)
            {
                logger.LogDebug("No expired URLs found during cleanup");
                return;
            }

            var deactivatedCount = 0;
            foreach (var url in expiredUrls.Where(u => u.IsActive))
            {
                url.Deactivate();
                await repository.UpdateAsync(url, cancellationToken);
                deactivatedCount++;
            }

            logger.LogInformation(
                "Cleanup completed: Found {TotalExpired} expired URLs, deactivated {Deactivated}",
                expiredUrls.Count,
                deactivatedCount);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred during URL cleanup");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Expiration Cleanup Service is stopping");
        await base.StopAsync(cancellationToken);
    }
}