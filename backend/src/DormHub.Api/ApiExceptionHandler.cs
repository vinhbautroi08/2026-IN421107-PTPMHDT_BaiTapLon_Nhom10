using DormHub.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace DormHub.Api;

public class ApiExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, code, detail) = exception switch
        {
            DomainException e => (e.Kind switch
            {
                ErrorKind.Forbidden => 403,
                ErrorKind.NotFound => 404,
                ErrorKind.Conflict => 409,
                ErrorKind.TooManyRequests => 429,
                ErrorKind.Unprocessable => 422,
                _ => 400
            }, e.ErrorCode, e.Message),
            ValidationException e => (400, "VALIDATION_FAILED", e.Message),
            _ => (0, "", "")
        };
        if (status == 0) return false;

        var problem = new ProblemDetails { Status = status, Title = code, Detail = detail };
        problem.Extensions["errorCode"] = code;
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problem, ct);
        return true;
    }
}
