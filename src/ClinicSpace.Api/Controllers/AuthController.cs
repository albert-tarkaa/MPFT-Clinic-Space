using ClinicSpace.Api.Auth;
using ClinicSpace.Api.Contracts;
using ClinicSpace.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AuthService auth, ClinicSpaceDbContext db, IWebHostEnvironment env) : ControllerBase
{
    [HttpPost("login"), AllowAnonymous]
    public async Task<ActionResult<SessionDto>> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await auth.LoginAsync(request.Email!, request.Password!, ct);

        // The same message for unknown email, wrong password and disabled account.
        if (result is null)
            return Problem(statusCode: 401, title: "Sign-in failed", detail: "Incorrect email or password.");

        // The token goes ONLY into the cookie. The response body says who you are, never the token.
        SessionCookie.Write(HttpContext, result.Token, result.Session.ExpiresAtUtc, secure: !env.IsDevelopment());
        return result.Session;
    }

    // The browser cannot clear an HttpOnly cookie itself, which is why logging out is a server call.
    [HttpPost("logout"), AllowAnonymous]
    public IActionResult Logout()
    {
        SessionCookie.Clear(HttpContext, secure: !env.IsDevelopment());
        return NoContent();
    }

    // Lets the front end restore the session after a page refresh (it cannot read the HttpOnly cookie).
    // Checks the database again so a disabled user is locked out now, not when the token expires.
    [HttpGet("me"), Authorize]
    public async Task<ActionResult<UserDto>> Me(CancellationToken ct)
    {
        var id = int.Parse(User.FindFirst("sub")!.Value);
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == id && u.IsActive, ct);
        return user is null
            ? Unauthorized()
            : new UserDto(user.UserId, user.Name, user.Email, user.Role);
    }
}