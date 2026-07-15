namespace ShortUrl.Api.Modules;

using System.Globalization;
using System.Text;
using ShortUrl.Api.Filters;
using ShortUrl.Core.Features.DeleteShortUrl;
using ShortUrl.Core.Features.ListUrls;

/// <summary>
/// Admin-only endpoints for bulk operations and statistics export.
/// Protected by the "X-Api-Key" header - see <see cref="ApiKeyAuthFilter"/> and the
/// "AdminApi" configuration section.
/// </summary>
public sealed class AdminModule : ICarterModule
{
    private const int ExportPageSize = 1000;

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/admin")
            .WithTags("Admin")
            .WithOpenApi()
            .AddEndpointFilter<ApiKeyAuthFilter>();

        group.MapGet("/export", async (
            string? format,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var query = new ListUrlsQuery(1, ExportPageSize, null, null, null, "CreatedAt", false);
            var result = await sender.Send(query, cancellationToken);

            if (result.IsFailure)
            {
                return Results.BadRequest(ApiResponse<object>.Fail(result.Error));
            }

            if (string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase))
            {
                var csv = BuildCsv(result.Value.Items);
                var bytes = Encoding.UTF8.GetBytes(csv);
                return Results.File(bytes, "text/csv", "shorturl-export.csv");
            }

            return Results.Ok(ApiResponse<IReadOnlyList<ShortUrlResponse>>.Ok(result.Value.Items));
        })
        .WithName("AdminExportUrls")
        .WithSummary("Export all short URLs as JSON or CSV")
        .Produces<ApiResponse<IReadOnlyList<ShortUrlResponse>>>()
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/urls/bulk-delete", async (
            BulkDeleteRequest request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            if (request.ShortCodes is not { Count: > 0 })
            {
                return Results.BadRequest(ApiResponse<object>.Fail("At least one short code must be provided."));
            }

            var succeeded = new List<string>();
            var failed = new List<string>();

            foreach (var shortCode in request.ShortCodes)
            {
                var result = await sender.Send(new DeleteShortUrlCommand(shortCode), cancellationToken);
                (result.IsSuccess ? succeeded : failed).Add(shortCode);
            }

            return Results.Ok(ApiResponse<BulkDeleteResult>.Ok(new BulkDeleteResult(succeeded, failed)));
        })
        .WithName("AdminBulkDeleteUrls")
        .WithSummary("Soft-delete multiple short URLs")
        .Produces<ApiResponse<BulkDeleteResult>>()
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);
    }

    private static string BuildCsv(IReadOnlyList<ShortUrlResponse> items)
    {
        var builder = new StringBuilder();
        builder.AppendLine("ShortCode,OriginalUrl,CreatedAt,ExpiresAt,IsActive,ClickCount");

        foreach (var item in items)
        {
            builder.AppendLine(string.Join(',',
                CsvEscape(item.ShortCode),
                CsvEscape(item.OriginalUrl),
                item.CreatedAt.ToString("O", CultureInfo.InvariantCulture),
                item.ExpiresAt?.ToString("O", CultureInfo.InvariantCulture) ?? string.Empty,
                item.IsActive,
                item.ClickCount));
        }

        return builder.ToString();
    }

    private static string CsvEscape(string value) =>
        value.Contains(',', StringComparison.Ordinal) || value.Contains('"', StringComparison.Ordinal)
            ? $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\""
            : value;
}

public sealed record BulkDeleteRequest(IReadOnlyList<string>? ShortCodes);

public sealed record BulkDeleteResult(IReadOnlyList<string> Succeeded, IReadOnlyList<string> Failed);
