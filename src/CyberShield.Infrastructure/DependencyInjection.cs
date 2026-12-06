using System.ClientModel;
using CyberShield.Application.Abstractions;
using CyberShield.Infrastructure.Ai;
using CyberShield.Infrastructure.Caching;
using CyberShield.Infrastructure.Messaging;
using CyberShield.Infrastructure.Persistence;
using CyberShield.Infrastructure.Persistence.Repositories;
using CyberShield.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using OpenAI;

namespace CyberShield.Infrastructure;

// Registers all Infrastructure classes. Program.cs calls builder.Services.AddInfrastructure(builder.Configuration).
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // Database (Supabase PostgreSQL). The connection string comes from user-secrets.
        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(config.GetConnectionString("Default")));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IIncidentRepository, IncidentRepository>();
        services.AddScoped<IPolicyRepository, PolicyRepository>();

        // Security
        services.Configure<JwtOptions>(config.GetSection(JwtOptions.SectionName));
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        // Cache and queue
        services.AddMemoryCache();
        services.AddSingleton<IDashboardCache, MemoryDashboardCache>();
        services.AddSingleton<IAnalysisQueue, ChannelAnalysisQueue>();

        // AI (Semantic Kernel). Only registered when a key exists; otherwise the offline fallbacks are used.
        var aiSection = config.GetSection(AiOptions.SectionName);
        services.Configure<AiOptions>(aiSection);
        var ai = aiSection.Get<AiOptions>() ?? new AiOptions();
        if (ai.IsConfigured)
        {
            services.AddKernel();
            if (ai.IsGemini)
            {
                // Native Gemini API (generativelanguage.googleapis.com), key sent the way Google expects.
                services.AddGoogleAIGeminiChatCompletion(ai.ChatModel, ai.ApiKey);
                services.AddGoogleAIEmbeddingGenerator(ai.EmbeddingModel, ai.ApiKey);
            }
            else
            {
                // Any OpenAI-compatible provider.
                var client = new OpenAIClient(new ApiKeyCredential(ai.ApiKey),
                    new OpenAIClientOptions { Endpoint = new Uri(ai.Endpoint) });
                services.AddOpenAIChatCompletion(ai.ChatModel, client);
                services.AddOpenAIEmbeddingGenerator(ai.EmbeddingModel, client);
            }
        }
        // Tests one chat call and one embedding call at startup and writes the result in the API console.
        services.AddHostedService<AiStartupCheck>();

        services.AddSingleton<ITextChunker, TextChunker>();
        services.AddScoped<IEmbeddingService, EmbeddingService>();
        services.AddScoped<IPolicyRetriever, PolicyRetriever>();
        services.AddScoped<IPhishingChecker, SemanticKernelPhishingChecker>();
        services.AddScoped<IIncidentAnalyzer, SemanticKernelIncidentAnalyzer>();

        return services;
    }
}
