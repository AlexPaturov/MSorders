using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Orders.Infrastructure.Customers.Exceptions;

namespace Orders.Infrastructure;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, detail, logLevel) = exception switch
        {
            CustomerNotFoundException => (StatusCodes.Status404NotFound, "Customer not found.", LogLevel.Warning),
            CustomersUnavailableException => (StatusCodes.Status503ServiceUnavailable, "Customer service is unavailable.", LogLevel.Warning),
            CustomersResponseException => (StatusCodes.Status502BadGateway, "Customer service returned an invalid response.", LogLevel.Warning),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.", LogLevel.Error)
        };

        _logger.Log(logLevel, exception, "Unhandled exception for {Path}", httpContext.Request.Path);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = detail,
            Detail = detail
        };

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;

    }
}
