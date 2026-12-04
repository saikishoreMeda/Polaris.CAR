using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Polaris.CAR.Domain.Exceptions;

namespace Polaris.CAR.API.Middleware;

internal sealed class CarConcurrencyExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not CarConcurrencyException)
            return ValueTask.FromResult(false);

        context.Response.StatusCode = StatusCodes.Status409Conflict;
        return problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails { Status = 409, Title = exception.Message }
        });
    }
}
