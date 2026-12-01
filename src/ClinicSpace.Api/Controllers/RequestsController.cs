using ClinicSpace.Api.Contracts;
using ClinicSpace.Api.Domain;
using ClinicSpace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicSpace.Api.Controllers;

[ApiController]
[Route("api/requests")]
[Authorize]
public sealed class RequestsController(RequestService requests) : ControllerBase
{
    // Who is calling comes from the signed token, never from anything the client sends in the body.
    private int UserId => int.Parse(User.FindFirst("sub")!.Value);

    [HttpPost, Authorize(Roles = nameof(RoleType.Requester))]
    public async Task<ActionResult<RequestDetailDto>> Create(CreateRequestDto dto, CancellationToken ct)
    {
        var created = await requests.CreateAsync(UserId, dto, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);   // 201 + a Location header
    }

    [HttpGet("mine"), Authorize(Roles = nameof(RoleType.Requester))]
    public Task<PagedResult<RequestSummaryDto>> Mine(int page = 1, int pageSize = 20, CancellationToken ct = default) =>
        requests.ListMineAsync(UserId, page, pageSize, ct);

    [HttpGet("{id:int}")]
    public async Task<RequestDetailDto> Get(int id, CancellationToken ct) =>
        await requests.GetAsync(id, UserId, User.IsInRole(nameof(RoleType.Admin)), ct);


    [HttpGet, Authorize(Roles = nameof(RoleType.Admin))]
    public Task<PagedResult<RequestSummaryDto>> List(
        RequestStatusType? status, string? sort, bool desc = true, int page = 1, int pageSize = 20, CancellationToken ct = default) =>
        requests.ListAllAsync(status, sort, desc, page, pageSize, ct);

    [HttpPost("{id:int}/decision"), Authorize(Roles = nameof(RoleType.Admin))]
    public async Task<RequestDetailDto> Decide(int id, DecisionDto dto, CancellationToken ct) =>
        await requests.DecideAsync(id, UserId, dto.Decision!.Value, ct);
}