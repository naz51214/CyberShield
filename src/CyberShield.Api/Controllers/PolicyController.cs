using CyberShield.Api.Infrastructure;
using CyberShield.Application.Dtos;
using CyberShield.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberShield.Api.Controllers;

// Admin uploads the company security policy as text (JSON body: title + text). GET lists uploaded policies.
[ApiController]
[Route("api/policy")]
[Authorize(Roles = Roles.Admin)]
public class PolicyController(IPolicyService policies) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<PolicyDocumentDto>> Upload(PolicyUploadRequest request, CancellationToken ct) =>
        Ok(await policies.UploadAsync(User.GetUserId(), request, ct));

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PolicyDocumentDto>>> GetAll(CancellationToken ct) =>
        Ok(await policies.GetAllAsync(ct));
}
