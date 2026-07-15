namespace ShortUrl.Api.HealthChecks;

using Microsoft.Extensions.Diagnostics.HealthChecks;

/// <summary>
/// Health check for infrastructure services
/// </summary>
public sealed class InfrastructureHealthCheck(
    IUrlRepository urlRepository,
    ILogger<InfrastructureHealthCheck> logger) : IHealthCheck
{
    /// <inheritdoc/>
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var count = await urlRepository.GetCountAsync(cancellationToken);

            var data = new Dictionary<string, object>
            {
                { "urlCount", count },
                { "timestamp", DateTime.UtcNow }
            };

            logger.LogDebug("Health check passed. URL count: {Count}", count);

            return HealthCheckResult.Healthy(
                "Infrastructure is healthy",
                data);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Health check failed");

            return HealthCheckResult.Unhealthy(
                "Infrastructure is unhealthy",
                ex);
        }
    }
}