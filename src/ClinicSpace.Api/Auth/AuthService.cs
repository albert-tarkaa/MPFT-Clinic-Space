using ClinicSpace.Api.Contracts;
using ClinicSpace.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Api.Auth;

public sealed record LoginResult(string Token, SessionDto Session);

public sealed class AuthService(ClinicSpaceDbContext db, TokenService tokens)
{
    // Checked against when the email is unknown, so "no such user" and "wrong password" take the same time.
    // Otherwise the response time would reveal which emails have accounts.
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("not-a-real-password", 12);

    /// <returns>null for ANY failure. The caller must not say which part was wrong.</returns>
    public async Task<LoginResult?> LoginAsync(string email, string password, CancellationToken ct)
    {
        var normalised = email.Trim().ToLowerInvariant();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == normalised, ct);

        var passwordOk = BCrypt.Net.BCrypt.Verify(password, user?.PasswordHash ?? DummyHash);
        if (user is null || !passwordOk || !user.IsActive) return null;

        var (token, expires) = tokens.CreateToken(user);
        return new LoginResult(token, new SessionDto(expires, new UserDto(user.UserId, user.Name, user.Email, user.Role)));
    }
}