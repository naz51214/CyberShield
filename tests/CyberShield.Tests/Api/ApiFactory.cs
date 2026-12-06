using CyberShield.Application.Abstractions;
using CyberShield.Domain.Entities;
using CyberShield.Domain.Enums;
using CyberShield.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CyberShield.Tests.Api;

// Starts the real API in memory (all controllers, JWT, roles, exception handler),
// but with an in-memory database instead of Supabase and no AI key (offline rules).
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "AdminPass123";

    private readonly string _databaseName = "cybershield-tests-" + Guid.NewGuid();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing"); // Program.cs skips migrations/seeding in Testing
        builder.UseSetting("Jwt:Key", "test-key-only-for-automated-tests-1234567890");
        builder.UseSetting("ConnectionStrings:Default", "Host=unused");
        builder.UseSetting("Ai:ApiKey", "");

        builder.ConfigureServices(services =>
        {
            // Swap PostgreSQL for the EF Core in-memory database.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<AppDbContext>));
            services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(_databaseName));
        });
    }

    // Puts one Admin user in the test database (like the real seeder does).
    public async Task SeedAdminAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (await db.Users.AnyAsync(u => u.Email == AdminEmail)) return;

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        db.Users.Add(User.Create("Test Admin", AdminEmail, hasher.Hash(AdminPassword), UserRole.Admin, DateTime.UtcNow));
        await db.SaveChangesAsync();
    }
}
