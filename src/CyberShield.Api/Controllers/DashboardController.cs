using CyberShield.Api.Infrastructure;
using CyberShield.Application.Dtos;
using CyberShield.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberShield.Api.Controllers;

// GET /api/dashboard/summary: numbers for the 4 cards and the chart (cached 30 seconds).
[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = Roles.Admin)]
public class DashboardController(IDashboardService dashboard) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> Summary(CancellationToken ct) =>
        Ok(await dashboard.GetSummaryAsync(ct));
}
