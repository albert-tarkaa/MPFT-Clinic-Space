using ClinicSpace.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicSpace.Api.Data.Configurations;

/// <summary>Lookup table with fixed IDs that mirror the RequestStatus enum.</summary>
public sealed class RequestStatusConfiguration : IEntityTypeConfiguration<RequestStatus>
{
    public void Configure(EntityTypeBuilder<RequestStatus> e)
    {
        e.ToTable("RequestStatuses");
        e.HasKey(x => x.StatusId);
        e.Property(x => x.StatusId).ValueGeneratedNever();
        e.Property(x => x.Name).HasMaxLength(50);
        e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("UQ_RequestStatuses_Name");
        e.HasData(Enum.GetValues<RequestStatusType>().Select(s => new RequestStatus { StatusId = s, Name = s.ToString() }));
    }
}
