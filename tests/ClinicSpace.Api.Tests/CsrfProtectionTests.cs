using System.Net;
using System.Net.Http.Json;
using ClinicSpace.Api.Contracts;

namespace ClinicSpace.Api.Tests;

public sealed class CsrfProtectionTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly LoginRequest ValidLogin = new(ApiFactory.RequesterEmail, ApiFactory.Password);

    private static HttpRequestMessage LoginRequestWith(string? origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = JsonContent.Create(ValidLogin) };
        if (origin is not null) request.Headers.Add("Origin", origin);
        return request;
    }

    [Fact]
    public async Task Post_WithoutTheCustomHeader_Returns403()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Remove("X-Requested-With");

        var response = await client.PostAsJsonAsync("/api/auth/login", ValidLogin);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));   // blocked before any login happened
    }

    [Fact]
    public async Task Post_WithAWrongHeaderValue_Returns403()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Remove("X-Requested-With");
        client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");

        var response = await client.PostAsJsonAsync("/api/auth/login", ValidLogin);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Logout_WithoutTheCustomHeader_Returns403()
    {
        // Logout is state-changing too: without protection a hostile page could sign people out.
        var client = await factory.CreateSignedInClientAsync();
        client.DefaultRequestHeaders.Remove("X-Requested-With");

        var response = await client.PostAsync("/api/auth/logout", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_WithoutTheCustomHeader_IsAllowed()
    {
        var client = await factory.CreateSignedInClientAsync();
        client.DefaultRequestHeaders.Remove("X-Requested-With");

        var response = await client.GetAsync("/api/regions");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Post_FromAForeignOrigin_Returns403()
    {
        var response = await factory.CreateClient().SendAsync(LoginRequestWith("https://evil.example"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("http://localhost:5173.malicious.example")]   // starts with the real origin: a StartsWith check would let it in
    [InlineData("http://localhost:5139")]                // wrong port
    [InlineData("null")]                                 // sandboxed pages and some redirects send the literal "null"
    public async Task Post_FromALookalikeOrigin_Returns403(string origin)
    {
        var response = await factory.CreateClient().SendAsync(LoginRequestWith(origin));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Post_FromTheAllowedOrigin_Succeeds()
    {
        var response = await factory.CreateClient().SendAsync(LoginRequestWith(ApiFactory.AllowedOrigin));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Post_WithNoOriginHeader_Succeeds()
    {
        // curl, server-to-server calls and some same-origin requests send no Origin. The custom header still guards them.
        var response = await factory.CreateClient().SendAsync(LoginRequestWith(origin: null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}