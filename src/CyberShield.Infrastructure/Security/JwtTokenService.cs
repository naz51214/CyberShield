using System.Security.Claims;
using System.Text;
using CyberShield.Application.Abstractions;
using CyberShield.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CyberShield.Infrastructure.Security;

// Creates the signed JWT returned after login. The "role" claim (Employee/Admin) drives [Authorize(Roles = ...)].
public class JwtTokenService(IOptions<JwtOptions> options, TimeProvider clock) : ITokenService
{
    public const string RoleClaim = "role";
    public const string NameClaim = "name";

    public (string Token, DateTime ExpiresAt) CreateToken(User user)
    {
        var jwt = options.Value;
        var expiresAt = clock.GetUtcNow().UtcDateTime.AddMinutes(jwt.ExpiryMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(NameClaim, user.FullName),
                new Claim(RoleClaim, user.Role.ToString())
            })
        };

        return (new JsonWebTokenHandler().CreateToken(descriptor), expiresAt);
    }
}
