using ClinicSpace.Api.Data;
using ClinicSpace.Api.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace ClinicSpace.Api.Tests;

/// <summary>
/// Starts the real API in-process, with the SQL Server database swapped for an in-memory one.
/// This works because the API gets its DbContext by dependency injection, so a test can replace it
/// without changing any application code.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Program.cs refuses to start without a connection string. It is never used, because the
        // DbContext is replaced below.
        builder.UseSetting("ConnectionStrings:Default", "Server=unused");

        var databaseName = Guid.NewGuid().ToString();   // a fresh in-memory database per factory
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ClinicSpaceDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ClinicSpaceDbContext>>();
            services.AddDbContext<ClinicSpaceDbContext>(o => o.UseInMemoryDatabase(databaseName));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        Seed(host.Services);
        return host;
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
        db.SaveChanges();
    }
}
