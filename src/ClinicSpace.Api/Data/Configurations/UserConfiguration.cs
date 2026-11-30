using ClinicSpace.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicSpace.Api.Data.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> e)
    {
        e.ToTable("Users", t => t.HasCheckConstraint("CK_Users_Email", "[Email] LIKE N'%_@_%._%'"));
        e.Property(x => x.Role).HasColumnName("RoleId");
        e.Property(x => x.Name).HasMaxLength(100);
        e.Property(x => x.Email).HasMaxLength(254);
        e.Property(x => x.PasswordHash).HasMaxLength(255).IsUnicode(false);
        e.Property(x => x.CreatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        e.Property(x => x.UpdatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        e.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UQ_Users_Email");
        e.HasOne<Role>().WithMany().HasForeignKey(x => x.Role).OnDelete(DeleteBehavior.Restrict);
    }
}
