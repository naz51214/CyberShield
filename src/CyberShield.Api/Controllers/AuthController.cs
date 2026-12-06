using CyberShield.Application.Dtos;
using CyberShield.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CyberShield.Api.Controllers;

// Public endpoints: sign up (always Employee) and login. Both return a JWT.
[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService auth) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct) =>
        Ok(await auth.RegisterAsync(request, ct));

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct) =>
        Ok(await auth.LoginAsync(request, ct));
}
