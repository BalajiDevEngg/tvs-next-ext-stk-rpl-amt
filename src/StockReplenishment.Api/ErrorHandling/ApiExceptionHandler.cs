using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StockReplenishment.Api.Domain;
using StockReplenishment.Api.Services;

namespace StockReplenishment.Api.ErrorHandling;

public sealed class ApiExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problemDetails = CreateProblemDetails(exception);
        if (problemDetails?.Status is not { } statusCode)
        {
            return false;
        }

        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception
        });
    }

    private static ProblemDetails? CreateProblemDetails(Exception exception) => exception switch
    {
        NotFoundException => new ProblemDetails
        {
            Status = StatusCodes.Status404NotFound,
            Title = "Resource not found",
            Detail = exception.Message
        },
        InvalidRequestStateException => new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Action not allowed in the current state",
            Detail = exception.Message
        },
        DbUpdateConcurrencyException => new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Concurrent update",
            Detail = "The request was changed by someone else. Reload it and try again."
        },
        DomainValidationException validation => new ValidationProblemDetails(
            new Dictionary<string, string[]> { [validation.Field] = [validation.Message] })
        {
            Status = StatusCodes.Status400BadRequest
        },
        _ => null
    };
}
