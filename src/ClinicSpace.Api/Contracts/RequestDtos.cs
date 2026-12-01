using System.ComponentModel.DataAnnotations;
using ClinicSpace.Api.Domain;

namespace ClinicSpace.Api.Contracts;

/// <summary>What the client sends to create a request. There is deliberately no RequesterId or Status:
/// the server takes who you are from your session and always starts a request as Submitted.</summary>
public sealed class CreateRequestDto : IValidatableObject
{
    [Required, RegularExpression("^[A-Za-z0-9-]{3,20}$", ErrorMessage = "Cost code must be 3-20 letters, digits or hyphens.")]
    public string? CostCode { get; init; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string? BudgetHolderName { get; init; }

    // Same shape as the database CHECK constraint: something@something.something, no spaces.
    [Required, StringLength(254), RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Enter a valid email address.")]
    public string? BudgetHolderEmail { get; init; }

    [Required, Range(1, int.MaxValue)]
    public int? BuildingId { get; init; }

    // DateTimeOffset makes the client say which time zone it means. We store UTC.
    [Required] public DateTimeOffset? StartTime { get; init; }
    [Required] public DateTimeOffset? EndTime { get; init; }

    // bool? with [Required]: leaving an answer out is an error, not a silent "No".
    [Required] public bool? SinkRequired { get; init; }
    [Required] public bool? ClinicalCouchRequired { get; init; }

    [StringLength(2000)] public string? AdditionalRequirements { get; init; }

    public bool AcceptedTerms { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext _)
    {
        if (!AcceptedTerms)
            yield return new ValidationResult("You must accept the Terms and Conditions.", [nameof(AcceptedTerms)]);
    }
}

public sealed record RequestSummaryDto(
    int Id, RequestStatusType Status, string RequesterName,
    string Region, string Site, string Building,
    DateTime StartUtc, DateTime EndUtc, DateTime CreatedAtUtc);

public sealed record RequestDetailDto(
    int Id, RequestStatusType Status,
    string RequesterName, string RequesterEmail,
    string CostCode, string BudgetHolderName, string BudgetHolderEmail,
    string Region, string Site, string Building,
    DateTime StartUtc, DateTime EndUtc,
    bool SinkRequired, bool ClinicalCouchRequired, string? AdditionalRequirements,
    DateTime TermsAcceptedAtUtc,
    string? ReviewedByName, DateTime? ReviewedAtUtc,
    DateTime CreatedAtUtc);

/// <summary>What an admin sends to decide a request. Only Accepted or Rejected are allowed (checked in the service).</summary>
public sealed class DecisionDto
{
    [Required] public RequestStatusType? Decision { get; init; }
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);