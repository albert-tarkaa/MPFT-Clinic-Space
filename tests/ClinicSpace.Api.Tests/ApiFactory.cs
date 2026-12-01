using ClinicSpace.Api.Data;
using ClinicSpace.Api.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using System.Net.Http.Json;
using ClinicSpace.Api.Contracts;
using ClinicSpace.Api.Email;

namespace ClinicSpace.Api.Tests;

/// <summary>
/// Starts the real API in-process, with the SQL Server database swapped for an in-memory one.
/// This works because the API gets its DbContext by dependency injection, so a test can replace it
/// without changing any application code.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string Password = "Test-Password-1";
    public const string RequesterEmail = "riley.requester@example.test";
    public const string AdminEmail = "pat.admin@example.test";
    public const string DisabledEmail = "dana.disabled@example.test";
    public const string LeaverEmail = "lee.leaver@example.test";
    public const string OtherRequesterEmail = "sam.other@example.test";

    /// <summary>Collects the emails the API would send, so tests can read them. No mail server needed.</summary>
    public FakeEmailSender Email { get; } = new();

    public const string AllowedOrigin = "http://localhost:5173";

    // Every client behaves like the real front end, which sends the CSRF header on all requests.
    // CSRF tests remove it to prove the API refuses requests without it.
    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Add("X-Requested-With", "ClinicSpace");
    }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // The real API's Program.cs configures a SQL Server DbContext. This test factory replaces it with an in-memory one.

        builder.UseSetting("Jwt:Key", "test-only-signing-key-0123456789-abcdefghij");
        builder.UseSetting("ConnectionStrings:Default", "Server=unused");
        builder.UseSetting("Security:AllowedOrigins:0", AllowedOrigin);

        var databaseName = Guid.NewGuid().ToString();   // a fresh in-memory database per factory
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ClinicSpaceDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ClinicSpaceDbContext>>();
            // The in-memory database is not shared between factories, so each test class gets a fresh one.
            services.AddDbContext<ClinicSpaceDbContext>(o => o.UseInMemoryDatabase(databaseName));
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Email);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        Seed(host.Services);
        return host;
    }

    /// <summary>A client that has already signed in. It keeps the session cookie, like a browser tab.</summary>
    public async Task<HttpClient> CreateSignedInClientAsync(string email = RequesterEmail)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
        response.EnsureSuccessStatusCode();
        return client;
    }

    // Deliberately inserted out of alphabetical order, so the sorting tests mean something.
    private static void Seed(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicSpaceDbContext>();
        db.Regions.AddRange(
            new Region
            {
                Name = "Staffordshire",
                Sites =
                [
                    new Site
                    {
                        Name = "Stafford Hub",
                        Buildings = [new Building { Name = "Birch House" }, new Building { Name = "Alder House" }],
                    },
                    new Site { Name = "Cannock Campus", Buildings = [new Building { Name = "Cedar House" }] },
                ],
            },
            new Region
            {
                Name = "Derbyshire",
                Sites = [new Site { Name = "Derby Hub", Buildings = [new Building { Name = "Fern House" }] }],
            });

        // Work factor 4 is the minimum: the tests stay fast. The login code verifies any bcrypt hash.
        var hash = BCrypt.Net.BCrypt.HashPassword(Password, 4);
        db.Users.AddRange(
        new User { Name = "Riley Requester", Email = RequesterEmail, PasswordHash = hash, Role = RoleType.Requester },
        new User { Name = "Pat Admin", Email = AdminEmail, PasswordHash = hash, Role = RoleType.Admin },
        new User { Name = "Dana Disabled", Email = DisabledEmail, PasswordHash = hash, Role = RoleType.Requester, IsActive = false },
        new User { Name = "Sam Other", Email = OtherRequesterEmail, PasswordHash = hash, Role = RoleType.Requester },
        new User { Name = "Lee Leaver", Email = LeaverEmail, PasswordHash = hash, Role = RoleType.Requester });
        db.SaveChanges();
    }
}

public sealed class FakeEmailSender : IEmailSender
{
    private readonly List<EmailMessage> _sent = [];
    public IReadOnlyList<EmailMessage> Sent { get { lock (_sent) return _sent.ToList(); } }

    /// <summary>Set to true to make every send fail, like a mail server that is down.</summary>
    public bool Fail { get; set; }

    public Task SendAsync(EmailMessage message, CancellationToken ct)
    {
        if (Fail) throw new InvalidOperationException("Mail server is down.");
        lock (_sent) _sent.Add(message);
        return Task.CompletedTask;
    }
}
