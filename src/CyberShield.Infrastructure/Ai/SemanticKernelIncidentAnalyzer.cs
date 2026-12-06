using CyberShield.Application.Abstractions;
using CyberShield.Domain.Entities;
using CyberShield.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace CyberShield.Infrastructure.Ai;

// AI analysis of a saved report (runs in the background worker).
// Returns type, severity, reason and 3 steps for the admin, based only on the policy (RAG).
// If the AI provider fails, it falls back to the offline rules, so a report never stays "Analyzing".
// (Database errors still go up to the worker, which retries 3 times.)
public class SemanticKernelIncidentAnalyzer(
    IServiceProvider services,
    IPolicyRetriever retriever,
    IOptions<AiOptions> options,
    ILogger<SemanticKernelIncidentAnalyzer> logger) : IIncidentAnalyzer
{
    private const string SystemPrompt = """
        You are the security analyst of a company. Analyze the security report below for the admin.
        Answer ONLY from the company policy sections given. If the policy does not cover it, say so in the reason.
        Return JSON only, no other text, with exactly these fields:
        {"type": "short incident type", "severity": "Low|Medium|High|Critical", "reason": "1-2 sentences",
         "steps": ["step 1", "step 2", "step 3"]}
        The steps array must have exactly 3 items.
        """;

    public async Task<AnalysisResult> AnalyzeAsync(Incident incident, CancellationToken ct = default)
    {
        if (!options.Value.IsConfigured)
            return RuleBasedIncidentAnalyzer.Analyze(incident);

        var question = $"{incident.Title}\n{incident.Category}\n{incident.Description}";
        var chunks = await retriever.RetrieveAsync(question, 3, ct);

        try
        {
            var chat = services.GetRequiredService<IChatCompletionService>();
            var history = new ChatHistory(SystemPrompt);
            history.AddUserMessage($"Company policy sections:\n{AiJson.PolicyContext(chunks)}\n\nReport:\n{question}");

            var answer = await chat.GetChatMessageContentAsync(history, cancellationToken: ct);
            var ai = AiJson.Parse<AiAnalysisAnswer>(answer.Content ?? "");

            if (ai.Steps is not { Count: 3 } || string.IsNullOrWhiteSpace(ai.Type) || string.IsNullOrWhiteSpace(ai.Reason))
                throw new FormatException("The AI answer did not have type, reason and exactly 3 steps.");

            var sources = chunks.Count == 0 ? "No policy uploaded" : string.Join(", ", chunks.Select(c => c.Label));
            return new AnalysisResult(ai.Type, ai.Severity, ai.Reason, ai.Steps, sources);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning("AI analysis failed for {Id}, using offline rules: {Error}", incident.Id, ex.GetBaseException().Message);
            return RuleBasedIncidentAnalyzer.Analyze(incident);
        }
    }

    private record AiAnalysisAnswer(string? Type, Severity Severity, string? Reason, List<string>? Steps);
}
