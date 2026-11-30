using ClinicSpace.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicSpace.Api.Data.Configurations;

public sealed class SiteConfiguration : IEntityTypeConfiguration<Site>
{
    public void Configure(EntityTypeBuilder<Site> e)
    {
        e.ToTable("Sites");
        e.Property(x => x.Name).HasMaxLength(150);
        e.HasOne(x => x.Region).WithMany(r => r.Sites).HasForeignKey(x => x.RegionId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.RegionId, x.Name }).IsUnique().HasDatabaseName("UQ_Sites_Region_Name");
    }
}
