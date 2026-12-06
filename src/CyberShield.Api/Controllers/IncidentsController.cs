using CyberShield.Api.Infrastructure;
using CyberShield.Application.Dtos;
using CyberShield.Application.Services;
using CyberShield.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberShield.Api.Controllers;

// Reports. Employees create and see their own; admins see all and change status.
[ApiController]
[Route("api/incidents")]
[Authorize]
public class IncidentsController(IReportService reports) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = Roles.Employee)]
    public async Task<ActionResult<IncidentDto>> Create(CreateIncidentRequest request, CancellationToken ct)
    {
        var created = await reports.CreateAsync(User.GetUserId(), request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("mine")]
    [Authorize(Roles = Roles.Employee)]
    public async Task<ActionResult<IReadOnlyList<IncidentDto>>> Mine(CancellationToken ct) =>
        Ok(await reports.GetMineAsync(User.GetUserId(), ct));

    // Example: GET /api/incidents?status=Open&severity=Critical&search=email
    [HttpGet]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<IReadOnlyList<IncidentDto>>> Search(
        [FromQuery] IncidentStatus? status, [FromQuery] Severity? severity,
        [FromQuery] IncidentCategory? category, [FromQuery] string? search, CancellationToken ct) =>
        Ok(await reports.SearchAsync(new IncidentFilter(status, severity, category, search), ct));

    [HttpGet("{id:guid}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<IncidentDetailDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await reports.GetByIdAsync(id, ct));

    [HttpPut("{id:guid}/status")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<IncidentDto>> ChangeStatus(Guid id, ChangeStatusRequest request, CancellationToken ct) =>
        Ok(await reports.ChangeStatusAsync(id, request.Status, ct));
}
