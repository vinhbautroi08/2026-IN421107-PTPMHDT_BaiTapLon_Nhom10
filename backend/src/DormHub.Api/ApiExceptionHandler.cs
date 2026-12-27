using DormHub.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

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
            // xmin: người khác vừa sửa dữ liệu này
            DbUpdateConcurrencyException => (409, "CONCURRENCY_CONFLICT", "Data was changed, please reload."),
            // unique index, ví dụ ux_contracts_student_active
            DbUpdateException { InnerException: PostgresException { SqlState: "23505" } } =>
                (409, "DUPLICATE_DATA", "Data already exists."),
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
