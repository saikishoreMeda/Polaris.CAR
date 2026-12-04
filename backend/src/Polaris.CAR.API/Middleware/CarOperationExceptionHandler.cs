using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Polaris.CAR.Application.Common;

namespace Polaris.CAR.API.Middleware;

internal sealed class CarOperationExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not CarOperationException failure) return ValueTask.FromResult(false);
        context.Response.StatusCode = failure.Failure switch
        {
            CarFailure.Invalid => 400, CarFailure.Forbidden => 403, CarFailure.Missing => 404, CarFailure.Conflict => 409,
            _ => 500
        };
        return problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails { Status = context.Response.StatusCode, Title = failure.Message }
        });
    }
}
