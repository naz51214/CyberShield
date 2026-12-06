using CyberShield.Application.Abstractions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CyberShield.Infrastructure.Ai;

// Turns text into a vector (embedding) with Semantic Kernel's embedding generator.
// Returns null when AI is off or the call fails, so the caller can use keyword matching instead.
public class EmbeddingService(
    IServiceProvider services,
    IOptions<AiOptions> options,
    ILogger<EmbeddingService> logger) : IEmbeddingService
{
    public async Task<float[]?> EmbedAsync(string text, CancellationToken ct = default)
    {
        if (!options.Value.IsConfigured)
            return null;

        try
        {
            var generator = services.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();
            var result = await generator.GenerateAsync(new[] { text }, cancellationToken: ct);
            return result[0].Vector.ToArray();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Embedding failed, keyword matching will be used.");
            return null;
        }
    }
}
