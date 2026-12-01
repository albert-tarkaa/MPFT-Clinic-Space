namespace ClinicSpace.Api.Infrastructure;

/// <summary>
/// Defence against cross-site request forgery (a malicious page making the user's browser call our API
/// with the session cookie attached). The cookie's SameSite=Strict is layer 1; this adds two more:
///   2. Every state-changing request must carry a custom header. A page on another site cannot add one
///      without the browser first asking us for permission (a CORS preflight), and we never grant it.
///   3. If the browser says which site the request came from (the Origin header), it must be one we trust.
/// </summary>
public sealed class CsrfProtectionMiddleware(RequestDelegate next, string[] allowedOrigins)
{
    public const string HeaderName = "X-Requested-With";
    public const string HeaderValue = "ClinicSpace";

    private static readonly HashSet<string> SafeMethods =
        new(StringComparer.OrdinalIgnoreCase) { "GET", "HEAD", "OPTIONS", "TRACE" };

    private readonly HashSet<string> _allowedOrigins = new(allowedOrigins, StringComparer.OrdinalIgnoreCase);

    public async Task InvokeAsync(HttpContext ctx)
    {
        // Safe methods only read data, so a forged one changes nothing.
        if (SafeMethods.Contains(ctx.Request.Method))
        {
            await next(ctx);
            return;
        }

        if (ctx.Request.Headers[HeaderName] != HeaderValue)
        {
            await Reject(ctx, $"Missing the {HeaderName} header.");
            return;
        }

        // Exact match on purpose: "http://localhost:5173.evil.example" must not slip through a StartsWith.
        if (ctx.Request.Headers.TryGetValue("Origin", out var origin) && !_allowedOrigins.Contains(origin.ToString()))
        {
            await Reject(ctx, "Request origin is not allowed.");
            return;
        }

        await next(ctx);
    }

    private static Task Reject(HttpContext ctx, string detail) =>
        Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Request blocked", detail: detail)
            .ExecuteAsync(ctx);
}

public static class CsrfProtectionExtensions
{
    // UseMiddleware takes "params object[]". Passing the string[] directly would spread it into one
    // argument per origin and the constructor would not match, so it is wrapped as a single argument.
    public static IApplicationBuilder UseCsrfProtection(this IApplicationBuilder app, string[] allowedOrigins) =>
        app.UseMiddleware<CsrfProtectionMiddleware>((object)allowedOrigins);
}