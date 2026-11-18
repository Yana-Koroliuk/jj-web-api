using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace JAM.API.RateLimiting;

internal static class RateLimitRejectionHandler
{
    internal static async ValueTask HandleAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;
        var isAuthenticated = httpContext.User.Identity?.IsAuthenticated ?? false;
        var logger = httpContext.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger("JAM.API.RateLimiting");
        var policyName = httpContext.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName
            ?? "rate-limited";

        int? retryAfterSeconds = null;

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
            httpContext.Response.Headers.RetryAfter = retryAfterSeconds.Value.ToString();
        }

        logger.LogWarning(
            "Rate limited request {Method} {Path}. Policy: {Policy}. Authenticated: {IsAuthenticated}. PartitionType: {PartitionType}. RetryAfterSeconds: {RetryAfterSeconds}",
            httpContext.Request.Method,
            httpContext.Request.Path,
            policyName,
            isAuthenticated,
            isAuthenticated ? "user" : "anonymous",
            retryAfterSeconds);

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too Many Requests",
            Detail = "Rate limit exceeded. Please retry later.",
            Extensions = new Dictionary<string, object?>
            {
                ["error"] = "RATE_LIMIT_EXCEEDED",
                ["policy"] = policyName
            }
        };

        if (retryAfterSeconds.HasValue)
        {
            problemDetails.Extensions["retryAfterSeconds"] = retryAfterSeconds.Value;
        }

        httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: cancellationToken);
    }
}
