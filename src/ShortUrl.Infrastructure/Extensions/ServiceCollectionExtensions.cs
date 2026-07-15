namespace ShortUrl.Infrastructure.Extensions;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;
using ShortUrl.Infrastructure.BackgroundServices;
using ShortUrl.Infrastructure.Data;
using ShortUrl.Infrastructure.Options;
using ShortUrl.Infrastructure.Repositories;
using ShortUrl.Infrastructure.Services;

/// <summary>
/// Extension methods for registering infrastructure services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds infrastructure layer services to the dependency injection container.
    /// When <c>Database:Provider</c> is configured the application uses an EF Core relational
    /// repository; otherwise it falls back to the thread-safe in-memory repository.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // Options
        services.Configure<ShortCodeOptions>(configuration.GetSection(ShortCodeOptions.SectionName));
        services.Configure<CacheOptions>(configuration.GetSection(CacheOptions.SectionName));
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));
        services.Configure<AdminApiOptions>(configuration.GetSection(AdminApiOptions.SectionName));
        services.Configure<MetricsOptions>(configuration.GetSection(MetricsOptions.SectionName));

        // Memory cache
        var cacheOptions = configuration.GetSection(CacheOptions.SectionName).Get<CacheOptions>() ?? new CacheOptions();
        services.AddMemoryCache(options => { options.SizeLimit = cacheOptions.MaxCacheSize; });

        // Repository - EF Core when a provider is configured, in-memory otherwise
        var dbOptions = configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>();
        if (dbOptions is { Provider.Length: > 0 })
        {
            services.AddDbContext<ShortUrlDbContext>(options =>
                ConfigureProvider(options, dbOptions));

            services.AddScoped<IUrlRepository, EfUrlRepository>();
            services.AddScoped<IUrlClickRepository, EfUrlClickRepository>();
        }
        else
        {
            services.AddSingleton<IUrlRepository, InMemoryUrlRepository>();
            services.AddSingleton<IUrlClickRepository, InMemoryUrlClickRepository>();
        }

        // Services
        services.AddSingleton<IShortCodeGenerator, Base62ShortCodeGenerator>();
        services.AddSingleton<IUrlValidator, UrlValidator>();
        services.AddSingleton<ICacheService, CacheService>();
        services.AddSingleton<IQrCodeService, QrCodeService>();
        services.AddScoped<IUrlShortenerService, UrlShortenerService>();

        // Background services
        var cleanupEnabled = configuration.GetValue<bool>("BackgroundServices:ExpirationCleanup:Enabled", true);
        if (cleanupEnabled)
            services.AddHostedService<ExpirationCleanupService>();

        return services;
    }

    private static void ConfigureProvider(DbContextOptionsBuilder options, DatabaseOptions dbOptions)
    {
        switch (dbOptions.Provider.Trim().ToUpperInvariant())
        {
            case "SQLSERVER":
                options.UseSqlServer(dbOptions.ConnectionString, sqlOptions =>
                    sqlOptions.EnableRetryOnFailure(maxRetryCount: 3));
                break;

            case "MYSQL":
                options.UseMySql(
                    dbOptions.ConnectionString,
                    ServerVersion.AutoDetect(dbOptions.ConnectionString),
                    mySqlOptions => mySqlOptions.EnableRetryOnFailure(maxRetryCount: 3));
                break;

            case "POSTGRESQL":
                options.UseNpgsql(dbOptions.ConnectionString, npgsqlOptions =>
                    npgsqlOptions.EnableRetryOnFailure(maxRetryCount: 3));
                break;

            case "SQLITE":
                options.UseSqlite(dbOptions.ConnectionString);
                break;

            default:
                throw new InvalidOperationException(
                    $"Unsupported database provider '{dbOptions.Provider}'. " +
                    "Accepted values: SqlServer, MySql, PostgreSql, Sqlite.");
        }
    }
}