using ClinicSpace.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicSpace.Api.Data.Configurations;

public sealed class ClinicalSpaceRequestConfiguration : IEntityTypeConfiguration<ClinicalSpaceRequest>
{
    public void Configure(EntityTypeBuilder<ClinicalSpaceRequest> e)
    {
        e.ToTable("ClinicalSpaceRequests", t =>
        {
            t.HasCheckConstraint("CK_Requests_EndAfterStart", "[EndUtc] > [StartUtc]");
            t.HasCheckConstraint("CK_Requests_BudgetEmail", "[BudgetHolderEmail] LIKE N'%_@_%._%'");
            // Either untouched (Submitted, no reviewer) or decided (Accepted/Rejected with reviewer + time).
            t.HasCheckConstraint("CK_Requests_ReviewConsistent",
                "([StatusId] = 1 AND [ReviewedByUserId] IS NULL AND [ReviewedAtUtc] IS NULL) " +
                "OR ([StatusId] IN (2, 3) AND [ReviewedByUserId] IS NOT NULL AND [ReviewedAtUtc] IS NOT NULL)");
        });
        e.HasKey(x => x.RequestId);
        e.Property(x => x.Status).HasColumnName("StatusId");
        e.Property(x => x.CostCode).HasMaxLength(50);
        e.Property(x => x.BudgetHolderName).HasMaxLength(100);
        e.Property(x => x.BudgetHolderEmail).HasMaxLength(254);
        e.Property(x => x.AdditionalRequirements).HasMaxLength(2000);
        e.Property(x => x.CreatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        e.Property(x => x.UpdatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        e.Property(x => x.RowVersion).IsRowVersion();

        // Two FKs to Users: Restrict so deleting a user can never silently delete requests.
        e.HasOne(x => x.Requester).WithMany().HasForeignKey(x => x.RequesterId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.ReviewedBy).WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Building).WithMany().HasForeignKey(x => x.BuildingId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<RequestStatus>().WithMany().HasForeignKey(x => x.Status).OnDelete(DeleteBehavior.Restrict);

        // The queries the app actually runs: "My Requests" and the admin list (newest first).
        e.HasIndex(x => new { x.RequesterId, x.CreatedAtUtc }).IsDescending(false, true).HasDatabaseName("IX_Requests_Requester_Created");
        e.HasIndex(x => new { x.Status, x.CreatedAtUtc }).IsDescending(false, true).HasDatabaseName("IX_Requests_Status_Created");
        e.HasIndex(x => x.BuildingId).HasDatabaseName("IX_Requests_Building");
    }
}
