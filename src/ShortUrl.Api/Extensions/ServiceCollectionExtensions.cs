namespace ShortUrl.Api.Extensions;

using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

/// <summary>
/// Extension methods for configuring API services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds API-specific services to the dependency injection container
    /// </summary>
    public static IServiceCollection AddApiServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // Add rate limiting
        services.AddRateLimiting(configuration);

        // Add response compression
        services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
        });

        return services;
    }

    private static IServiceCollection AddRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var rateLimitConfig = configuration.GetSection("RateLimiting");
        var enabled = rateLimitConfig.GetValue<bool>("Enabled");

        if (!enabled)
        {
            return services;
        }

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddFixedWindowLimiter("fixed", limiterOptions =>
            {
                limiterOptions.PermitLimit = rateLimitConfig.GetValue<int>("PermitLimit");
                limiterOptions.Window = rateLimitConfig.GetValue<TimeSpan>("Window");
                limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                limiterOptions.QueueLimit = rateLimitConfig.GetValue<int>("QueueLimit");
            });

            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    await context.HttpContext.Response.WriteAsJsonAsync(
                        new
                        {
                            error = "Too many requests",
                            retryAfter = retryAfter.TotalSeconds
                        },
                        cancellationToken: token);
                }
                else
                {
                    await context.HttpContext.Response.WriteAsJsonAsync(
                        new { error = "Too many requests. Please try again later." },
                        cancellationToken: token);
                }
            };
        });

        return services;
    }
}