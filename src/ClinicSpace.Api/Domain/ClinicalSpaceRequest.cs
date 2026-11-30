namespace ClinicSpace.Api.Domain;

public class ClinicalSpaceRequest
{
    public int RequestId { get; set; }

    public int RequesterId { get; set; }
    public User Requester { get; set; } = null!;

    public required string CostCode { get; set; }
    public required string BudgetHolderName { get; set; }
    public required string BudgetHolderEmail { get; set; }

    public int BuildingId { get; set; }
    public Building Building { get; set; } = null!;

    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }

    public bool SinkRequired { get; set; }
    public bool ClinicalCouchRequired { get; set; }
    public string? AdditionalRequirements { get; set; }

    public DateTime TermsAcceptedAtUtc { get; set; }

    public RequestStatusType Status { get; set; } = RequestStatusType.Submitted;
    public int? ReviewedByUserId { get; set; }
    public User? ReviewedBy { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
