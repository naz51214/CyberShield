namespace CyberShield.Application.Dtos;

// DTO = Data Transfer Object: the shape of data that goes over HTTP.
// These records are shared with the Razor screens (CyberShield.Shared), so client and server use the same types.

public record RegisterRequest(string FullName, string Email, string Password);

public record LoginRequest(string Email, string Password);

public record AuthResponse(string Token, DateTime ExpiresAt, Guid UserId, string FullName, string Email, string Role);
