using ClinicSpace.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicSpace.Api.Data.Configurations;

public sealed class BuildingConfiguration : IEntityTypeConfiguration<Building>
{
    public void Configure(EntityTypeBuilder<Building> e)
    {
        e.ToTable("Buildings");
        e.Property(x => x.Name).HasMaxLength(150);
        e.HasOne(x => x.Site).WithMany(s => s.Buildings).HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.SiteId, x.Name }).IsUnique().HasDatabaseName("UQ_Buildings_Site_Name");
    }
}
