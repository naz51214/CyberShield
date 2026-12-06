using CyberShield.Application.Abstractions;
using CyberShield.Application.Common;
using CyberShield.Application.Dtos;
using CyberShield.Domain.Entities;
using CyberShield.Domain.Enums;

namespace CyberShield.Application.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
}

// Sign up and login. Sign up ALWAYS creates an Employee: nobody can make themselves Admin.
public class AuthService(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher hasher,
    ITokenService tokens,
    TimeProvider clock) : IAuthService
{
    public const int MinPasswordLength = 8;

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < MinPasswordLength)
            throw new ValidationException($"Password needs at least {MinPasswordLength} characters.");

        if (await users.EmailExistsAsync(User.NormalizeEmail(request.Email ?? ""), ct))
            throw new ConflictException("This email is already registered.");

        // Role is fixed to Employee here (security rule).
        var user = User.Create(request.FullName, request.Email ?? "", hasher.Hash(request.Password),
            UserRole.Employee, clock.GetUtcNow().UtcDateTime);

        await users.AddAsync(user, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return CreateResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync(User.NormalizeEmail(request.Email ?? ""), ct);

        // Same error for "no user" and "wrong password", so attackers cannot guess emails.
        if (user is null || !hasher.Verify(request.Password ?? "", user.PasswordHash))
            throw new InvalidCredentialsException();

        return CreateResponse(user);
    }

    private AuthResponse CreateResponse(User user)
    {
        var (token, expiresAt) = tokens.CreateToken(user);
        return new AuthResponse(token, expiresAt, user.Id, user.FullName, user.Email, user.Role.ToString());
    }
}
