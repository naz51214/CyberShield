using System.Text;
using System.Text.Json.Serialization;
using CyberShield.Api.Hubs;
using CyberShield.Api.Infrastructure;
using CyberShield.Api.Workers;
using CyberShield.Application;
using CyberShield.Application.Abstractions;
using CyberShield.Infrastructure;
using CyberShield.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// 1) Layers: Application services + Infrastructure (EF Core, JWT, AI, cache, queue).
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// 2) Controllers. Enums go over JSON as text ("Open", "Critical") instead of numbers.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// 3) JWT authentication with roles.
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
if (jwt.Key.Length < 32)
    throw new InvalidOperationException("Jwt:Key is missing or shorter than 32 characters. Set it with dotnet user-secrets.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false; // keep claim names as "sub" and "role"
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            RoleClaimType = JwtTokenService.RoleClaim,
            NameClaimType = JwtTokenService.NameClaim
        };
        // SignalR from the browser sends the token in the query string (?access_token=...).
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                var token = ctx.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && ctx.HttpContext.Request.Path.StartsWithSegments(IncidentsHub.Path))
                    ctx.Token = token;
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

// 4) Real-time + background analysis.
builder.Services.AddSignalR()
    .AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton<IRealtimeNotifier, SignalRRealtimeNotifier>();
builder.Services.AddHostedService<AnalysisWorker>();

// 5) CORS so the PWA (another address) can call the API.
var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

var app = builder.Build();

// Print the allowed CORS origins in the logs, so a wrong Railway variable is easy to spot.
app.Logger.LogInformation("CORS origins: {Origins}", string.Join(", ", origins.Select(o => $"[{o}]")));

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // http://localhost:5092/openapi/v1.json
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<IncidentsHub>(IncidentsHub.Path);

// Apply migrations and create the admin (skipped in tests).
if (!app.Environment.IsEnvironment("Testing"))
    await DbSeeder.SeedAsync(app.Services);

app.Run();

// Lets the test project start the API in memory (WebApplicationFactory<Program>).
public partial class Program { }
