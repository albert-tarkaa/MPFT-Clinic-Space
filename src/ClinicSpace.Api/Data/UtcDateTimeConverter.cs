using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ClinicSpace.Api.Data;

/// <summary>SQL Server returns DateTime with Kind=Unspecified; re-tag it as UTC so JSON carries a 'Z'.</summary>
public sealed class UtcDateTimeConverter()
    : ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,   // runs when SAVING
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));               // runs when READING