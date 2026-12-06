using CyberShield.Application.Abstractions;
using CyberShield.Domain.Entities;
using CyberShield.Domain.Enums;
using CyberShield.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberShield.Api.Infrastructure;

// Runs once at startup: applies EF migrations and creates the one Admin account.
// The admin password comes from user-secrets (Admin:Password), never from code.
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync();

        var email = User.NormalizeEmail(config["Admin:Email"] ?? "");
        var password = config["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Admin:Email or Admin:Password is not set, so no admin was seeded.");
            return;
        }

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        if (!await db.Users.AnyAsync(u => u.Email == email))
        {
            db.Users.Add(User.Create(config["Admin:FullName"] ?? "Admin", email, hasher.Hash(password),
                UserRole.Admin, DateTime.UtcNow));
            await db.SaveChangesAsync();
            logger.LogInformation("Admin account {Email} created.", email);
        }

        if (config.GetValue<bool>("SeedDemoData") && !await db.Incidents.AnyAsync())
        {
            await DemoData.SeedAsync(db, hasher);
            logger.LogInformation("Demo reports created.");
        }
    }
}
