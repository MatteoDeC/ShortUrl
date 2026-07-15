namespace ShortUrl.Api.Modules;

using ShortUrl.Core.Features.GetOriginalUrl;
using ShortUrl.Core.Features.RecordClickDetails;

public sealed class RedirectModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/{shortCode}", async (
            string shortCode,
            HttpRequest request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var query = new GetOriginalUrlQuery(shortCode);
            var result = await sender.Send(query, cancellationToken);

            if (result.IsSuccess)
            {
                var userAgent = request.Headers.UserAgent.FirstOrDefault();
                var referrer = request.Headers.Referer.FirstOrDefault();
                await sender.Send(
                    new RecordClickDetailsCommand(shortCode, userAgent, referrer),
                    cancellationToken);

                return Results.Redirect(result.Value, permanent: false);
            }

            if (result.Error.Contains("not found", StringComparison.OrdinalIgnoreCase))
            {
                return Results.NotFound(new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "URL Not Found",
                    Detail = result.Error
                });
            }

            if (result.Error.Contains("expired", StringComparison.OrdinalIgnoreCase))
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status410Gone,
                    title: "URL Expired",
                    detail: result.Error);
            }

            if (result.Error.Contains("no longer active", StringComparison.OrdinalIgnoreCase))
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status410Gone,
                    title: "URL Inactive",
                    detail: result.Error);
            }

            return Results.BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid Request",
                Detail = result.Error
            });
        })
        .WithName("RedirectToOriginalUrl")
        .WithSummary("Redirect to original URL")
        .WithTags("Redirect")
        .ExcludeFromDescription()
        .Produces(StatusCodes.Status302Found)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status410Gone);
    }
}