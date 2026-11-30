using ClinicSpace.Api.Contracts;
using ClinicSpace.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Api.Controllers;

[ApiController]
[Route("api/regions")]
[Authorize]
public sealed class RegionsController(ClinicSpaceDbContext db) : ControllerBase
{
    /// <summary>The whole Region -> Site -> Building tree, for the dependent dropdowns.</summary>
    [HttpGet]
    public async Task<ActionResult<List<RegionDto>>> GetAll(CancellationToken ct) =>
        await db.Regions
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new RegionDto(
                r.RegionId,
                r.Name,
                r.Sites.OrderBy(s => s.Name).Select(s => new SiteDto(
                    s.SiteId,
                    s.Name,
                    s.Buildings.OrderBy(b => b.Name).Select(b => new BuildingDto(b.BuildingId, b.Name)).ToList()
                )).ToList()))
            .ToListAsync(ct);
}
