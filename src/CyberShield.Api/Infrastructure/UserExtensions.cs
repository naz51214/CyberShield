using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace CyberShield.Api.Infrastructure;

public static class UserExtensions
{
    // Reads the logged-in user's id from the "sub" claim of the JWT.
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
            ? id
            : throw new UnauthorizedAccessException("Invalid token.");
}

// Role names used in [Authorize(Roles = ...)].
public static class Roles
{
    public const string Employee = "Employee";
    public const string Admin = "Admin";
}
