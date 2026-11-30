namespace ClinicSpace.Api.Auth;

// The JWT travels in this cookie. HttpOnly means page JavaScript cannot read it, so a script-injection bug cannot steal the token. SameSite=Strict means the browser never sends it on cross-site requests.
public static class SessionCookie
{
    public const string Name = "cs_session";

    private static CookieOptions Options(bool secure, DateTime? expiresUtc) => new()
    {
        HttpOnly = true,
        Secure = secure,                       // only over HTTPS (relaxed for plain-HTTP local development)
        SameSite = SameSiteMode.Strict,
        Path = "/",
        Expires = expiresUtc is null ? null : new DateTimeOffset(DateTime.SpecifyKind(expiresUtc.Value, DateTimeKind.Utc)),
        IsEssential = true,                    // a login cookie, not a tracking one
    };

    public static void Write(HttpContext ctx, string token, DateTime expiresUtc, bool secure) =>
        ctx.Response.Cookies.Append(Name, token, Options(secure, expiresUtc));

    public static void Clear(HttpContext ctx, bool secure) =>
        ctx.Response.Cookies.Delete(Name, Options(secure, null));
}