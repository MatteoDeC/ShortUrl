namespace ShortUrl.Core.Extensions;

using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for registering core services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds core domain services to the dependency injection container
    /// </summary>
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Add MediatR
        services.AddMediatR(typeof(ServiceCollectionExtensions).Assembly);

        // Add FluentValidation
        services.AddValidatorsFromAssembly(typeof(ServiceCollectionExtensions).Assembly);

        return services;
    }
}
