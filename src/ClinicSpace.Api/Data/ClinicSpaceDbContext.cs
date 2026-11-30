using ClinicSpace.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Api.Data;

public class ClinicSpaceDbContext(DbContextOptions<ClinicSpaceDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Region> Regions => Set<Region>();
    public DbSet<Site> Sites => Set<Site>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<ClinicalSpaceRequest> ClinicalSpaceRequests => Set<ClinicalSpaceRequest>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<RequestStatus> RequestStatuses => Set<RequestStatus>();

    protected override void ConfigureConventions(ModelConfigurationBuilder b)
    {
        // Every DateTime is UTC and datetime2(0). SQL Server returns Kind=Unspecified, so re-tag as UTC
        // on the way out, otherwise the JSON would be serialised without a 'Z' and clients misread it.
        b.Properties<DateTime>()
            .HaveColumnType("datetime2(0)")
            .HaveConversion<UtcDateTimeConverter>();
    }

    // Picks up every IEntityTypeConfiguration<T> in Data/Configurations, so a new table needs no edit here.
    protected override void OnModelCreating(ModelBuilder m) =>
        m.ApplyConfigurationsFromAssembly(typeof(ClinicSpaceDbContext).Assembly);
}
