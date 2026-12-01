using ClinicSpace.Api.Contracts;
using ClinicSpace.Api.Data;
using ClinicSpace.Api.Domain;
using ClinicSpace.Api.Email;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Api.Services;

public sealed class RequestService(ClinicSpaceDbContext db, TimeProvider clock, IEmailSender email, ILogger<RequestService> log)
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

    // Admin

    /// <summary>All requests, for admins. Filter by status, sort by a whitelisted column, page the result.</summary>
    public async Task<PagedResult<RequestSummaryDto>> ListAllAsync(
        RequestStatusType? status, string? sort, bool descending, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = db.ClinicalSpaceRequests.AsNoTracking().AsQueryable();
        if (status is not null) query = query.Where(r => r.Status == status);

        // Only these names are accepted, so a client can never choose an arbitrary column.
        IOrderedQueryable<ClinicalSpaceRequest> ordered = (sort?.ToLowerInvariant()) switch
        {
            null or "" or "created" => descending ? query.OrderByDescending(r => r.CreatedAtUtc) : query.OrderBy(r => r.CreatedAtUtc),
            "start" => descending ? query.OrderByDescending(r => r.StartUtc) : query.OrderBy(r => r.StartUtc),
            "status" => descending ? query.OrderByDescending(r => r.Status) : query.OrderBy(r => r.Status),
            "requester" => descending ? query.OrderByDescending(r => r.Requester.Name) : query.OrderBy(r => r.Requester.Name),
            _ => throw new ValidationFailedException(new Dictionary<string, string[]> { ["sort"] = ["Sort must be created, start, status or requester."] }),
        };
        ordered = descending ? ordered.ThenByDescending(r => r.RequestId) : ordered.ThenBy(r => r.RequestId);   // stable paging

        var total = await ordered.CountAsync(ct);
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new RequestSummaryDto(
                r.RequestId, r.Status, r.Requester.Name,
                r.Building.Site.Region.Name, r.Building.Site.Name, r.Building.Name,
                r.StartUtc, r.EndUtc, r.CreatedAtUtc))
            .ToListAsync(ct);
        return new PagedResult<RequestSummaryDto>(items, total, page, pageSize);
    }

    public async Task<RequestDetailDto> DecideAsync(int id, int adminId, RequestStatusType decision, CancellationToken ct)
    {
        if (decision is not (RequestStatusType.Accepted or RequestStatusType.Rejected))
            throw new ValidationFailedException(new Dictionary<string, string[]> { ["Decision"] = ["Decision must be Accepted or Rejected."] });

        var r = await db.ClinicalSpaceRequests.Include(x => x.Requester).FirstOrDefaultAsync(x => x.RequestId == id, ct)
        ?? throw new NotFoundException("Request not found.");
        if (r.Status != RequestStatusType.Submitted)
            throw new ConflictException($"This request has already been {r.Status.ToString().ToLowerInvariant()}.");

        var now = Now();
        r.Status = decision;
        r.ReviewedByUserId = adminId;
        r.ReviewedAtUtc = now;
        r.UpdatedAtUtc = now;
        try
        {
            // EF puts RowVersion in the UPDATE's WHERE clause. If another admin saved first, no row matches and EF throws.
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("This request was changed by someone else. Refresh and try again.");
        }

                var result = await Detail(db.ClinicalSpaceRequests.AsNoTracking().Where(x => x.RequestId == id)).SingleAsync(ct);
        await NotifyAsync(result, r.Requester.Email, ct);
        return result;
    }

    // The decision is already saved, so a failed email must not turn it into an error response.
    // Trade-off: the notification can be lost. A production design would use an outbox table and a retry worker.
    private async Task NotifyAsync(RequestDetailDto d, string to, CancellationToken ct)
    {
        try
        {
            var verb = d.Status.ToString().ToLowerInvariant();
            await email.SendAsync(new EmailMessage(to,
                Subject: $"Clinical space request #{d.Id} {verb}",
                Body: $"""
                    Hello {d.RequesterName},

                    Your request for {d.Building} ({d.Site}, {d.Region}) on {d.StartUtc:dd MMM yyyy HH:mm} UTC has been {verb} by {d.ReviewedByName}.

                    Clinic Space
                    """), ct);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Decision on request {RequestId} saved, but the notification email failed", d.Id);
        }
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