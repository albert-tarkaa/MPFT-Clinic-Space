using ClinicSpace.Api.Contracts;
using ClinicSpace.Api.Data;
using ClinicSpace.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Api.Services;

public sealed class RequestService(ClinicSpaceDbContext db, TimeProvider clock)
{
    public const int MaxPageSize = 100;

    public async Task<RequestDetailDto> CreateAsync(int requesterId, CreateRequestDto dto, CancellationToken ct)
    {
        var now = Now();
        var start = ToSeconds(dto.StartTime!.Value.UtcDateTime);
        var end = ToSeconds(dto.EndTime!.Value.UtcDateTime);

        // Rules that depend on "now" or on other rows are checked here. The database cannot do them:
        // a CHECK constraint must not depend on the current time.
        var errors = new Dictionary<string, string[]>();
        if (start <= now) errors[nameof(dto.StartTime)] = ["Start must be in the future."];
        if (end <= start) errors[nameof(dto.EndTime)] = ["End must be after the start."];
        if (!await db.Buildings.AnyAsync(b => b.BuildingId == dto.BuildingId, ct))
            errors[nameof(dto.BuildingId)] = ["Choose a valid building."];
        if (errors.Count > 0) throw new ValidationFailedException(errors);

        var entity = new ClinicalSpaceRequest
        {
            RequesterId = requesterId,
            CostCode = dto.CostCode!.Trim().ToUpperInvariant(),
            BudgetHolderName = dto.BudgetHolderName!.Trim(),
            BudgetHolderEmail = dto.BudgetHolderEmail!.Trim().ToLowerInvariant(),
            BuildingId = dto.BuildingId!.Value,
            StartUtc = start,
            EndUtc = end,
            SinkRequired = dto.SinkRequired!.Value,
            ClinicalCouchRequired = dto.ClinicalCouchRequired!.Value,
            AdditionalRequirements = string.IsNullOrWhiteSpace(dto.AdditionalRequirements) ? null : dto.AdditionalRequirements.Trim(),
            TermsAcceptedAtUtc = now,
            Status = RequestStatusType.Submitted,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };
        db.ClinicalSpaceRequests.Add(entity);
        await db.SaveChangesAsync(ct);

        return await Detail(db.ClinicalSpaceRequests.AsNoTracking().Where(r => r.RequestId == entity.RequestId)).SingleAsync(ct);
    }

    public async Task<PagedResult<RequestSummaryDto>> ListMineAsync(int userId, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);   // never return an unbounded list

        var query = db.ClinicalSpaceRequests.AsNoTracking()
            .Where(r => r.RequesterId == userId)
            .OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.RequestId);   // the tie-breaker keeps paging stable

        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new RequestSummaryDto(
                r.RequestId, r.Status, r.Requester.Name,
                r.Building.Site.Region.Name, r.Building.Site.Name, r.Building.Name,
                r.StartUtc, r.EndUtc, r.CreatedAtUtc))
            .ToListAsync(ct);
        return new PagedResult<RequestSummaryDto>(items, total, page, pageSize);
    }

    /// <summary>An admin can read any request. A requester can read only their own, and for anyone else's
    /// we say "not found" rather than "forbidden", so the API never confirms that someone else's ID exists.</summary>
    public async Task<RequestDetailDto> GetAsync(int id, int userId, bool isAdmin, CancellationToken ct)
    {
        var query = db.ClinicalSpaceRequests.AsNoTracking().Where(r => r.RequestId == id);
        if (!isAdmin) query = query.Where(r => r.RequesterId == userId);
        return await Detail(query).SingleOrDefaultAsync(ct) ?? throw new NotFoundException("Request not found.");
    }

    private static IQueryable<RequestDetailDto> Detail(IQueryable<ClinicalSpaceRequest> q) =>
        q.Select(r => new RequestDetailDto(
            r.RequestId, r.Status, r.Requester.Name, r.Requester.Email,
            r.CostCode, r.BudgetHolderName, r.BudgetHolderEmail,
            r.Building.Site.Region.Name, r.Building.Site.Name, r.Building.Name,
            r.StartUtc, r.EndUtc, r.SinkRequired, r.ClinicalCouchRequired, r.AdditionalRequirements,
            r.TermsAcceptedAtUtc,
            r.ReviewedBy != null ? r.ReviewedBy.Name : null, r.ReviewedAtUtc, r.CreatedAtUtc));

    private DateTime Now() => ToSeconds(clock.GetUtcNow().UtcDateTime);

    // The columns are datetime2(0). Truncating here means what we return equals what is stored.
    private static DateTime ToSeconds(DateTime utc) =>
        new(utc.Ticks - utc.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
}