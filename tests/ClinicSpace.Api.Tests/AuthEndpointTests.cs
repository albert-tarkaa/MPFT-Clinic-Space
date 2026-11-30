using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClinicSpace.Api.Contracts;
using ClinicSpace.Api.Data;
using ClinicSpace.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicSpace.Api.Tests;

public sealed class AuthEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // The API sends enums as names ("Admin"), so the test must read them the same way.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static LoginRequest Login(string email, string password = ApiFactory.Password) => new(email, password);

    // The raw "cs_session=...; path=/; samesite=strict; httponly" header the browser would receive.
    private static string SetCookieHeader(HttpResponseMessage response) =>
        response.Headers.GetValues("Set-Cookie").Single(h => h.StartsWith("cs_session=", StringComparison.Ordinal));

    private static string TokenFrom(HttpResponseMessage response) =>
        SetCookieHeader(response).Split(';')[0]["cs_session=".Length..];

    [Fact]
    public async Task Login_WithCorrectCredentials_ReturnsTheUser()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", Login(ApiFactory.RequesterEmail));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var session = await response.Content.ReadFromJsonAsync<SessionDto>(Json);
        Assert.NotNull(session);
        Assert.Equal(ApiFactory.RequesterEmail, session.User.Email);
        Assert.Equal(RoleType.Requester, session.User.Role);
        Assert.True(session.ExpiresAtUtc > DateTime.UtcNow);
    }

    [Fact]
    public async Task Login_SetsAnHttpOnlySameSiteStrictCookie()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", Login(ApiFactory.RequesterEmail));

        var cookie = SetCookieHeader(response).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
    }

    [Fact]
    public async Task Login_NeverPutsTheTokenInTheResponseBody()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", Login(ApiFactory.RequesterEmail));

        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(TokenFrom(response), body);
        Assert.DoesNotContain("token", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_SendsTheRoleAsAName_NotANumber()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", Login(ApiFactory.AdminEmail));

        Assert.Contains("\"role\":\"Admin\"", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_IgnoresEmailCaseAndSurroundingSpaces()
    {
        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/auth/login", Login("  Riley.Requester@EXAMPLE.test "));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401_AndSetsNoCookie()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", Login(ApiFactory.RequesterEmail, "wrong"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Login_UnknownEmail_GivesTheSameAnswerAsAWrongPassword()
    {
        var client = factory.CreateClient();

        var wrongPassword = await client.PostAsJsonAsync("/api/auth/login", Login(ApiFactory.RequesterEmail, "wrong"));
        var unknownEmail = await client.PostAsJsonAsync("/api/auth/login", Login("nobody@example.test"));

        // If these differed, an attacker could tell which emails have accounts.
        Assert.Equal(wrongPassword.StatusCode, unknownEmail.StatusCode);
        var a = await wrongPassword.Content.ReadFromJsonAsync<ProblemDetails>();
        var b = await unknownEmail.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(a);
        Assert.NotNull(b);
        Assert.Equal(a.Title, b.Title);
        Assert.Equal(a.Detail, b.Detail);   // (the traceId differs per request, so the whole body cannot be compared)
    }

    [Fact]
    public async Task Login_DisabledAccount_Returns401_EvenWithTheRightPassword()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", Login(ApiFactory.DisabledEmail));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithMissingFields_Returns400()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithoutACookie_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_AfterLogin_ReturnsTheSignedInUser()
    {
        var client = await factory.CreateSignedInClientAsync(ApiFactory.AdminEmail);

        var me = await client.GetFromJsonAsync<UserDto>("/api/auth/me", Json);

        Assert.NotNull(me);
        Assert.Equal(ApiFactory.AdminEmail, me.Email);
        Assert.Equal(RoleType.Admin, me.Role);
    }

    [Fact]
    public async Task Me_AfterLogout_Returns401()
    {
        var client = await factory.CreateSignedInClientAsync();

        var logout = await client.PostAsync("/api/auth/logout", content: null);
        var me = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Me_WithATamperedToken_Returns401()
    {
        var login = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", Login(ApiFactory.RequesterEmail));
        var token = TokenFrom(login);
        var tampered = token[..^3] + (token.EndsWith("AAA") ? "BBB" : "AAA");   // corrupt the signature

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Add("Cookie", $"cs_session={tampered}");
        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithTheTokenInAnAuthorizationHeader_Returns401()
    {
        // A perfectly valid token, sent the "wrong" way. The cookie is the only accepted route.
        var login = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", Login(ApiFactory.RequesterEmail));

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", TokenFrom(login));
        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_AfterTheAccountIsDisabled_Returns401_EvenThoughTheTokenIsStillValid()
    {
        var client = await factory.CreateSignedInClientAsync(ApiFactory.LeaverEmail);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicSpaceDbContext>();
            var leaver = await db.Users.SingleAsync(u => u.Email == ApiFactory.LeaverEmail);
            leaver.IsActive = false;
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }
}