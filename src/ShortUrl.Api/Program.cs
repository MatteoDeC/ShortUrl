using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Prometheus;
using ShortUrl.Api.Filters;
using ShortUrl.Api.HealthChecks;
using ShortUrl.Infrastructure.Data;
using ShortUrl.Infrastructure.Options;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
builder.Host.UseSerilog((context, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "ShortUrl")
        .Enrich.WithProperty("Environment", context.HostingEnvironment.EnvironmentName)
        .WriteTo.Console(
            outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}",
            formatProvider: System.Globalization.CultureInfo.InvariantCulture)
        .WriteTo.File(
            path: "logs/shorturl-.log",
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 30,
            outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}",
            formatProvider: System.Globalization.CultureInfo.InvariantCulture);
});

// Add services to container
builder.Services.AddHttpContextAccessor();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "ShortUrl API",
        Version = "v1",
        Description = "A modern URL shortener service built with .NET 10",
        Contact = new()
        {
            Url = new Uri("https://github.com/MatteoDeC/ShortUrl")
        }
    });

    // Lets Swagger UI's "Authorize" button attach the admin "X-Api-Key" header to requests -
    // required for /api/admin/* endpoints and for /metrics when Metrics:RequireApiKey is enabled.
    const string apiKeyScheme = "ApiKey";
    options.AddSecurityDefinition(apiKeyScheme, new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Name = "X-Api-Key",
        Description = "Admin API key. Required for /api/admin/* endpoints (disabled by default via AdminApi:Enabled)."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference(apiKeyScheme, document)] = []
    });
});

// Add CORS - reads allowed origins from configuration; falls back to open policy when none configured
builder.Services.AddCors(options =>
{
    var corsSection = builder.Configuration.GetSection("Cors");
    var allowedOrigins = corsSection.GetSection("AllowedOrigins").Get<string[]>();
    var allowCredentials = corsSection.GetValue<bool>("AllowCredentials");

    options.AddPolicy("CorsPolicy", policy =>
    {
        if (allowedOrigins is { Length: > 0 })
        {
            policy.WithOrigins(allowedOrigins).AllowAnyMethod().AllowAnyHeader();
            if (allowCredentials)
                policy.AllowCredentials();
        }
        else
        {
            policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
        }
    });
});

// Add Health Checks
builder.Services.AddHealthChecks()
    .AddCheck<InfrastructureHealthCheck>("infrastructure");

builder.Services.AddSingleton<InfrastructureHealthCheck>();

// Add Carter for Minimal API organization
builder.Services.AddCarter();

// Add application layers
builder.Services.AddCore();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiServices(builder.Configuration);

// Configure JSON options
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    options.SerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    options.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});

var app = builder.Build();

// Configure middleware pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "ShortUrl API v1");
        options.RoutePrefix = string.Empty;
    });
}

app.UseResponseCompression();
app.UseHttpsRedirection();

// Prometheus metrics - tracks request duration/count; scraped at /metrics
app.UseHttpMetrics();

app.UseSerilogRequestLogging(options =>
{
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
        diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
        diagnosticContext.Set("RemoteIpAddress", httpContext.Connection.RemoteIpAddress);
    };
});

app.UseCors("CorsPolicy");
app.UseRateLimiter();

// Add global exception handler
app.UseExceptionHandler(exceptionHandlerApp =>
{
    exceptionHandlerApp.Run(async context =>
    {
        context.Response.ContentType = "application/problem+json";

        var exceptionHandlerFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
        if (exceptionHandlerFeature is not null)
        {
            var exception = exceptionHandlerFeature.Error;

            Log.Error(exception, "Unhandled exception occurred");

            var problemDetails = new Microsoft.AspNetCore.Mvc.ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An error occurred",
                Detail = app.Environment.IsDevelopment() ? exception.Message : "An internal server error occurred",
                Instance = context.Request.Path
            };

            context.Response.StatusCode = problemDetails.Status.Value;
            await context.Response.WriteAsJsonAsync(problemDetails);
        }
    });
});

// Map Carter endpoints
app.MapCarter();

// Map health checks
app.MapHealthChecks("/health");

// Map Prometheus scraping endpoint - optionally protected by the same admin API key
// (Metrics:RequireApiKey), otherwise restrict access at the network/ingress level.
var metricsOptions = app.Configuration.GetSection(MetricsOptions.SectionName).Get<MetricsOptions>();
if (metricsOptions is { RequireApiKey: true })
{
    app.Use(async (context, next) =>
    {
        if (context.Request.Path.StartsWithSegments("/metrics", StringComparison.Ordinal))
        {
            var adminOptions = context.RequestServices.GetRequiredService<IOptions<AdminApiOptions>>().Value;
            var unauthorizedResult = ApiKeyAuthFilter.Validate(context, adminOptions);
            if (unauthorizedResult is not null)
            {
                await unauthorizedResult.ExecuteAsync(context).ConfigureAwait(false);
                return;
            }
        }

        await next(context).ConfigureAwait(false);
    });
}

app.MapMetrics("/metrics");

// Startup log
app.Lifetime.ApplicationStarted.Register(() =>
{
    Log.Information("ShortUrl API started successfully");
    Log.Information("Environment: {Environment}", app.Environment.EnvironmentName);
});

app.Lifetime.ApplicationStopping.Register(() =>
{
    Log.Information("ShortUrl API is shutting down...");
});

try
{
    Log.Information("Starting ShortUrl API...");

    // Database initialisation - creates the schema on first run when a provider is configured.
    // EnsureCreated() is a no-op when the schema already exists.
    var dbConfig = app.Configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>();
    if (dbConfig is { Provider.Length: > 0 })
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ShortUrlDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
        Log.Information("Database initialised (provider: {Provider})", dbConfig.Provider);
    }

    await app.RunAsync();
    return 0;
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}
