using ClinicSpace.Api.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ClinicSpace.Api.Infrastructure;

/// <summary>
/// The one place that turns exceptions into problem+json responses. Expected errors get a helpful message.
/// Anything unexpected is logged in full, but the client only sees a generic message and a traceId, so
/// stack traces, SQL text and connection strings never leak.
/// </summary>
public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> log, IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        ProblemDetails body;
        switch (ex)
        {
            case ValidationFailedException v:
                body = new ValidationProblemDetails(v.Errors) { Status = 400, Title = "One or more validation errors occurred." };
                break;
            case NotFoundException n:
                body = new ProblemDetails { Status = 404, Title = "Not found", Detail = n.Message };
                break;
            case ConflictException c:
                body = new ProblemDetails { Status = 409, Title = "Conflict", Detail = c.Message };
                break;
            default:
                log.LogError(ex, "Unhandled exception for {Method} {Path}", ctx.Request.Method, ctx.Request.Path);
                body = new ProblemDetails
                {
                    Status = 500,
                    Title = "An unexpected error occurred.",
                    Detail = "Please try again. If it keeps happening, quote the traceId to support.",
                };
                break;
        }

        ctx.Response.StatusCode = body.Status!.Value;
        return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = ctx, ProblemDetails = body, Exception = ex });
    }
}