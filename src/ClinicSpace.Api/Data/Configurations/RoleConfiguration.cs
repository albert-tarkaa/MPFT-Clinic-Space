using ClinicSpace.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicSpace.Api.Data.Configurations;

/// <summary>Lookup table with fixed IDs that mirror the Role enum.</summary>
public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> e)
    {
        e.ToTable("Roles");
        e.HasKey(x => x.RoleId);
        e.Property(x => x.RoleId).ValueGeneratedNever();
        e.Property(x => x.Name).HasMaxLength(50);
        e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("UQ_Roles_Name");
        e.HasData(Enum.GetValues<RoleType>().Select(r => new Role { RoleId = r, Name = r.ToString() }));
    }
}
