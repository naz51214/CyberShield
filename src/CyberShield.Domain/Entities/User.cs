using CyberShield.Domain.Enums;
using CyberShield.Domain.Exceptions;

namespace CyberShield.Domain.Entities;

public class User
{
    private User() { }

    public Guid Id { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public static User Create(string fullName, string email, string passwordHash, UserRole role, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("Name is required.");

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new DomainException("A valid email is required.");

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("Password hash is required.");

        return new User
        {
            Id = Guid.NewGuid(),
            FullName = fullName.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            Role = role,
            CreatedAt = now
        };
    }
}
