using CyberShield.Application.Abstractions;
using CyberShield.Application.Dtos;
using CyberShield.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace CyberShield.Infrastructure.Ai;

// AI phishing check with Semantic Kernel + RAG.
// 1) find the top 3 policy chunks, 2) put them in the prompt, 3) ask for JSON only, 4) parse it.
// Any problem -> offline rule-based answer, so the employee always gets a result.
public class SemanticKernelPhishingChecker(
    IServiceProvider services,
    IPolicyRetriever retriever,
    IOptions<AiOptions> options,
    ILogger<SemanticKernelPhishingChecker> logger) : IPhishingChecker
{
    private const string SystemPrompt = """
        You are the security assistant of a company. Decide if the email below is phishing.
        Answer ONLY from the company policy sections given. If the policy does not cover something, say so in the reasons.
        Return JSON only, no other text, with exactly these fields:
        {"isPhishing": true|false, "confidence": 0-100, "reasons": ["..."], "recommendedAction": "...",
         "suggestedTitle": "short title", "suggestedCategory": "Phishing|Malware|DataLeak|LostDevice|Other",
         "suggestedDescription": "2-3 sentences for the security team"}
        """;

    public async Task<PhishingCheckResult> CheckAsync(string emailText, CancellationToken ct = default)
    {
        if (!options.Value.IsConfigured)
            return RuleBasedPhishingChecker.Check(emailText);

        try
        {
            var chunks = await retriever.RetrieveAsync(emailText, 3, ct);
            var chat = services.GetRequiredService<IChatCompletionService>();

            var history = new ChatHistory(SystemPrompt);
            history.AddUserMessage($"Company policy sections:\n{AiJson.PolicyContext(chunks)}\n\nEmail:\n{emailText}");

            var answer = await chat.GetChatMessageContentAsync(history, cancellationToken: ct);
            var ai = AiJson.Parse<AiPhishingAnswer>(answer.Content ?? "");

            return new PhishingCheckResult(
                ai.IsPhishing,
                Math.Clamp(ai.Confidence, 0, 100),
                ai.Reasons ?? new List<string>(),
                ai.RecommendedAction ?? "",
                ai.SuggestedTitle ?? "Suspicious email",
                ai.SuggestedCategory ?? IncidentCategory.Phishing,
                ai.SuggestedDescription ?? emailText,
                chunks.Select(c => c.Label).ToList(),
                UsedFallback: false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Short, clear line in the API console (e.g. "401 API key not valid") instead of a long stack trace.
            logger.LogWarning("AI phishing check failed, using offline rules: {Error}",
                ex is HttpOperationException http && !string.IsNullOrWhiteSpace(http.ResponseContent)
                    ? $"{(int?)http.StatusCode} {http.ResponseContent}" : ex.GetBaseException().Message);
            return RuleBasedPhishingChecker.Check(emailText);
        }
    }

    // Shape of the JSON the model returns.
    private record AiPhishingAnswer(bool IsPhishing, int Confidence, List<string>? Reasons, string? RecommendedAction,
        string? SuggestedTitle, IncidentCategory? SuggestedCategory, string? SuggestedDescription);
}
