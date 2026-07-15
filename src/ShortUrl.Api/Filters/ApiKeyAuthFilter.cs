namespace ShortUrl.Api.Filters;

using System.Security.Cryptography;
using System.Text;
using ShortUrl.Infrastructure.Options;

/// <summary>
/// Endpoint filter that protects admin endpoints with a shared API key supplied via the
/// "X-Api-Key" request header. Returns 403 when the admin surface is disabled or unconfigured,
/// and 401 when the supplied key does not match.
/// </summary>
public sealed class ApiKeyAuthFilter(IOptions<AdminApiOptions> options) : IEndpointFilter
{
    private const string ApiKeyHeaderName = "X-Api-Key";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var unauthorizedResult = Validate(context.HttpContext, options.Value);
        if (unauthorizedResult is not null)
        {
            return unauthorizedResult;
        }

        return await next(context).ConfigureAwait(false);
    }

    /// <summary>
    /// Validates the "X-Api-Key" header against the configured admin API key.
    /// Returns <c>null</c> when the request is authorized, or an <see cref="IResult"/>
    /// describing the failure (403 disabled / 401 invalid key) otherwise. Shared between the
    /// admin endpoint filter and any other endpoint (e.g. <c>/metrics</c>) that opts in to the
    /// same key-based protection.
    /// </summary>
    public static IResult? Validate(HttpContext httpContext, AdminApiOptions adminOptions)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(adminOptions);

        if (!adminOptions.Enabled || string.IsNullOrEmpty(adminOptions.ApiKey))
        {
            return Results.Problem(
                title: "Admin API disabled",
                detail: "The admin API is not enabled on this instance.",
                statusCode: StatusCodes.Status403Forbidden);
        }

        if (!httpContext.Request.Headers.TryGetValue(ApiKeyHeaderName, out var providedKey) ||
            !IsMatch(providedKey.ToString(), adminOptions.ApiKey))
        {
            return Results.Problem(
                title: "Unauthorized",
                detail: "A valid X-Api-Key header is required.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        return null;
    }

    private static bool IsMatch(string provided, string expected)
    {
        var providedBytes = Encoding.UTF8.GetBytes(provided);
        var expectedBytes = Encoding.UTF8.GetBytes(expected);

        // Lengths differ -> not a match, but still compare against a same-length buffer
        // to avoid leaking length information through timing.
        if (providedBytes.Length != expectedBytes.Length)
        {
            _ = CryptographicOperations.FixedTimeEquals(providedBytes, providedBytes);
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
    }
}
