using CyberShield.Api.Infrastructure;
using CyberShield.Application.Dtos;
using CyberShield.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberShield.Api.Controllers;

// POST /api/checks: the employee pastes an email, the AI says if it is phishing and fills the form.
[ApiController]
[Route("api/checks")]
[Authorize(Roles = Roles.Employee)]
public class ChecksController(IReportService reports) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<PhishingCheckResult>> Check(PhishingCheckRequest request, CancellationToken ct) =>
        Ok(await reports.CheckEmailAsync(request.EmailText, ct));
}
