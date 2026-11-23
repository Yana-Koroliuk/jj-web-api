using FluentValidation;
using JAM.Application.Abstractions.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace JAM.API.Handlers;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly Dictionary<Type, Func<HttpContext, Exception, CancellationToken, Task>> _exceptionHandlers;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IProblemDetailsService problemDetailsService)
    {
        _logger = logger;
        _problemDetailsService = problemDetailsService;
        _exceptionHandlers = new()
        {
            { typeof(ValidationException), HandleFluentValidationExceptionAsync },
            { typeof(UnauthorizedAccessException), HandleUnauthorizedAccessExceptionAsync },
            { typeof(NotFoundException), HandleNotFoundExceptionAsync },
            { typeof(BadRequestException), HandleBadRequestExceptionAsync },
            { typeof(ConflictException), HandleConflictExceptionAsync },
            { typeof(QuotasValidationException), HandleQuotasValidationExceptionAsync },
            { typeof(UpstreamDependencyException), HandleUpstreamDependencyExceptionAsync }
        };
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Handling exception of type {ExceptionType}.", exception.GetType().Name);

        if (_exceptionHandlers.TryGetValue(exception.GetType(), out var handler))
        {
            await handler(httpContext, exception, cancellationToken);

            return true;
        }

        await HandleGenericExceptionAsync(httpContext, exception, cancellationToken);

        return true;
    }

    private async Task HandleQuotasValidationExceptionAsync(HttpContext httpContext, Exception ex, CancellationToken cancellationToken)
    {
        var detail = string.IsNullOrWhiteSpace(ex.Message)
            ? "Your current plan limits have been reached."
            : ex.Message;

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = "Quota Exceeded",
            Detail = detail,
            Extensions = new Dictionary<string, object?>
            {
                { "error", "QUOTA_EXCEEDED" },
                { "messages", detail}
            }
        };

        await WriteProblemDetailsAsync(httpContext, problemDetails, cancellationToken);
    }

    private async Task HandleUpstreamDependencyExceptionAsync(HttpContext httpContext, Exception ex, CancellationToken cancellationToken)
    {
        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status502BadGateway,
            Title = "Bad Gateway",
            Detail = ex.Message
        };

        await WriteProblemDetailsAsync(httpContext, problemDetails, cancellationToken, ex);
    }

    private async Task HandleConflictExceptionAsync(HttpContext httpContext, Exception ex, CancellationToken cancellationToken)
    {
        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Conflict",
            Detail = ex.Message
        };

        await WriteProblemDetailsAsync(httpContext, problemDetails, cancellationToken, ex);
    }

    private async Task HandleFluentValidationExceptionAsync(HttpContext httpContext, Exception ex, CancellationToken cancellationToken)
    {
        var validationException = (ValidationException)ex;
        var validationErrors = validationException.Errors.GroupBy(e => e.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(e => e.ErrorMessage).ToArray());

        var problemDetails = new ProblemDetails()
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation Error",
            Detail = ex.Message,
            Extensions = new Dictionary<string, object?>
            {
                { "errors", validationErrors }
            }
        };

        await WriteProblemDetailsAsync(httpContext, problemDetails, cancellationToken, ex);
    }

    private async Task HandleUnauthorizedAccessExceptionAsync(HttpContext httpContext, Exception ex, CancellationToken cancellationToken)
    {
        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Unauthorized",
            Detail = "You are not authorized to access this resource."
        };

        await WriteProblemDetailsAsync(httpContext, problemDetails, cancellationToken, ex);
    }

    private async Task HandleNotFoundExceptionAsync(HttpContext httpContext, Exception ex, CancellationToken cancellationToken)
    {
        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status404NotFound,
            Title = "Not Found",
            Detail = ex.Message
        };

        await WriteProblemDetailsAsync(httpContext, problemDetails, cancellationToken, ex);
    }

    private async Task HandleBadRequestExceptionAsync(HttpContext httpContext, Exception ex, CancellationToken cancellationToken)
    {
        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Bad Request",
            Detail = ex.Message
        };

        await WriteProblemDetailsAsync(httpContext, problemDetails, cancellationToken, ex);
    }

    private async Task HandleGenericExceptionAsync(HttpContext httpContext, Exception ex, CancellationToken cancellationToken)
    {
        _logger.LogError(ex, "An unexpected error occurred.");

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "Server Error",
            Detail = "An unexpected error occurred. Please try again later."
        };

        await WriteProblemDetailsAsync(httpContext, problemDetails, cancellationToken, ex);
    }

    private async Task WriteProblemDetailsAsync(
        HttpContext httpContext,
        ProblemDetails problemDetails,
        CancellationToken cancellationToken,
        Exception? exception = null)
    {
        httpContext.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;
        await _problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception
        });
    }
}
