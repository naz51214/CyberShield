namespace CyberShield.Infrastructure.Security;

// Read from the "Jwt" config section. Jwt:Key comes from user-secrets, never from GitHub.
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "CyberShield";
    public string Audience { get; set; } = "CyberShield";
    public string Key { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 480;
}
