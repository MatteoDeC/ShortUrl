namespace ShortUrl.Api.Modules;

using ShortUrl.Core.Features.CreateShortUrl;
using ShortUrl.Core.Features.DeleteShortUrl;
using ShortUrl.Core.Features.GetClickTimeline;
using ShortUrl.Core.Features.GetQrCode;
using ShortUrl.Core.Features.GetStatistics;
using ShortUrl.Core.Features.GetUrlInfo;
using ShortUrl.Core.Features.ListUrls;
using ShortUrl.Core.Features.UpdateShortUrl;

public sealed class UrlShortenerModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api")
            .WithTags("URL Shortener")
            .WithOpenApi();

        group.MapPost("/shorten", async (
            CreateShortUrlRequest request,
            ISender sender,
            IValidator<CreateShortUrlRequest> validator,
            CancellationToken cancellationToken) =>
        {
            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            var command = new CreateShortUrlCommand(
                request.OriginalUrl,
                request.CustomAlias,
                request.ExpiresInDays);

            var result = await sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? Results.Created($"/api/urls/{result.Value.ShortCode}", ApiResponse<ShortUrlResponse>.Ok(result.Value))
                : Results.BadRequest(ApiResponse<ShortUrlResponse>.Fail(result.Error));
        })
        .WithName("CreateShortUrl")
        .WithSummary("Create a new short URL")
        .Produces<ApiResponse<ShortUrlResponse>>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesValidationProblem();

        group.MapGet("/urls/{shortCode}", async (
            string shortCode,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var query = new GetUrlInfoQuery(shortCode);
            var result = await sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(ApiResponse<ShortUrlResponse>.Ok(result.Value))
                : Results.NotFound(ApiResponse<ShortUrlResponse>.Fail(result.Error));
        })
        .WithName("GetUrlInfo")
        .WithSummary("Get URL information")
        .Produces<ApiResponse<ShortUrlResponse>>()
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/urls/{shortCode}/stats", async (
            string shortCode,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var query = new GetStatisticsQuery(shortCode);
            var result = await sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(ApiResponse<UrlStatisticsResponse>.Ok(result.Value))
                : Results.NotFound(ApiResponse<UrlStatisticsResponse>.Fail(result.Error));
        })
        .WithName("GetStatistics")
        .WithSummary("Get URL statistics")
        .Produces<ApiResponse<UrlStatisticsResponse>>()
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/urls/{shortCode}", async (
            string shortCode,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var command = new DeleteShortUrlCommand(shortCode);
            var result = await sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : Results.NotFound(ApiResponse<object>.Fail(result.Error));
        })
        .WithName("DeleteShortUrl")
        .WithSummary("Delete a short URL")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/urls", async (
            int? page,
            int? pageSize,
            bool? isActive,
            bool? isExpired,
            string? searchTerm,
            string? sortBy,
            bool? ascending,
            ISender sender,
            IValidator<ListUrlsRequest> validator,
            CancellationToken cancellationToken) =>
        {
            var request = new ListUrlsRequest
            {
                Page = page ?? 1,
                PageSize = pageSize ?? 10,
                IsActive = isActive,
                IsExpired = isExpired,
                SearchTerm = searchTerm,
                SortBy = sortBy ?? "CreatedAt",
                Ascending = ascending ?? false
            };

            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            var query = new ListUrlsQuery(
                request.Page,
                request.PageSize,
                request.IsActive,
                request.IsExpired,
                request.SearchTerm,
                request.SortBy,
                request.Ascending);

            var result = await sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(ApiResponse<PagedResponse<ShortUrlResponse>>.Ok(result.Value))
                : Results.BadRequest(ApiResponse<PagedResponse<ShortUrlResponse>>.Fail(result.Error));
        })
        .WithName("ListUrls")
        .WithSummary("List all URLs")
        .Produces<ApiResponse<PagedResponse<ShortUrlResponse>>>()
        .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPatch("/urls/{shortCode}", async (
            string shortCode,
            UpdateShortUrlRequest request,
            ISender sender,
            IValidator<UpdateShortUrlRequest> validator,
            CancellationToken cancellationToken) =>
        {
            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
                return Results.ValidationProblem(validationResult.ToDictionary());

            var command = new UpdateShortUrlCommand(shortCode, request.ExpiresInDays);
            var result = await sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(ApiResponse<ShortUrlResponse>.Ok(result.Value))
                : Results.NotFound(ApiResponse<ShortUrlResponse>.Fail(result.Error));
        })
        .WithName("UpdateShortUrl")
        .WithSummary("Update a short URL expiration")
        .Produces<ApiResponse<ShortUrlResponse>>()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesValidationProblem();

        group.MapGet("/urls/{shortCode}/qr", async (
            string shortCode,
            int? size,
            string? format,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var query = new GetQrCodeQuery(shortCode, size ?? 300);
            var result = await sender.Send(query, cancellationToken);

            if (result.IsFailure)
                return Results.NotFound(ApiResponse<QrCodeResponse>.Fail(result.Error));

            // ?format=png returns raw PNG bytes; default returns JSON with base64
            if (string.Equals(format, "png", StringComparison.OrdinalIgnoreCase))
            {
                var pngBytes = Convert.FromBase64String(result.Value.QrCodeBase64);
                return Results.File(pngBytes, "image/png", $"{shortCode}.png");
            }

            return Results.Ok(ApiResponse<QrCodeResponse>.Ok(result.Value));
        })
        .WithName("GetQrCode")
        .WithSummary("Generate a QR code for a short URL")
        .Produces<ApiResponse<QrCodeResponse>>()
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/urls/{shortCode}/analytics", async (
            string shortCode,
            int? days,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var query = new GetClickTimelineQuery(shortCode, days ?? 30);
            var result = await sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(ApiResponse<ClickTimelineResponse>.Ok(result.Value))
                : Results.NotFound(ApiResponse<ClickTimelineResponse>.Fail(result.Error));
        })
        .WithName("GetClickTimeline")
        .WithSummary("Get click analytics timeline for a short URL")
        .Produces<ApiResponse<ClickTimelineResponse>>()
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}