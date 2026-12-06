using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace CyberShield.Infrastructure.Ai;

// Runs once when the API starts: one tiny chat call and one embedding call.
// Prints "AI CHECK: chat OK" or the exact error, so a wrong key or model is easy to find.
public class AiStartupCheck(IServiceProvider services, IOptions<AiOptions> options, ILogger<AiStartupCheck> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var ai = options.Value;
        if (!ai.IsConfigured)
        {
            logger.LogWarning("AI CHECK: no Ai:ApiKey set. The app runs in OFFLINE mode (rule-based checks).");
            return;
        }

        try
        {
            var chat = services.GetRequiredService<IChatCompletionService>();
            var answer = await chat.GetChatMessageContentAsync("Reply with the single word OK.", cancellationToken: stoppingToken);
            logger.LogInformation("AI CHECK: chat OK ({Provider}, model {Model}): {Answer}", ai.Provider, ai.ChatModel, answer.Content?.Trim());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError("AI CHECK: chat FAILED ({Provider}, model {Model}): {Error}", ai.Provider, ai.ChatModel, Describe(ex));
        }

        try
        {
            var generator = services.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();
            var vectors = await generator.GenerateAsync(new[] { "test" }, cancellationToken: stoppingToken);
            logger.LogInformation("AI CHECK: embeddings OK (model {Model}, {Size} numbers per vector)", ai.EmbeddingModel, vectors[0].Vector.Length);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError("AI CHECK: embeddings FAILED (model {Model}): {Error}. Keyword search will be used.", ai.EmbeddingModel, Describe(ex));
        }
    }

    // HttpOperationException carries the provider's JSON error (e.g. "API key not valid"), which is the useful part.
    private static string Describe(Exception ex) =>
        ex is HttpOperationException http && !string.IsNullOrWhiteSpace(http.ResponseContent)
            ? $"{(int?)http.StatusCode} {http.ResponseContent}"
            : ex.GetBaseException().Message;
}
