using CyberShield.Application.Dtos;
using CyberShield.Domain.Entities;
using CyberShield.Domain.Enums;

namespace CyberShield.Application.Abstractions;

// AI interfaces. The Infrastructure layer implements them with Semantic Kernel.

public interface IPhishingChecker
{
    Task<PhishingCheckResult> CheckAsync(string emailText, CancellationToken ct = default);
}

// Raw AI result for one incident; the domain then checks the "exactly 3 steps" rule.
public record AnalysisResult(string Type, Severity Severity, string Reason, IReadOnlyList<string> Steps, string Sources);

public interface IIncidentAnalyzer
{
    Task<AnalysisResult> AnalyzeAsync(Incident incident, CancellationToken ct = default);
}

// One policy chunk found by RAG search.
public record RetrievedChunk(string DocumentTitle, int ChunkIndex, string Text, double Score)
{
    public string Label => $"{DocumentTitle} #{ChunkIndex + 1}";
}

public interface IPolicyRetriever
{
    Task<IReadOnlyList<RetrievedChunk>> RetrieveAsync(string question, int top = 3, CancellationToken ct = default);
}

public interface ITextChunker
{
    IReadOnlyList<string> Split(string text, int maxChunkLength = 500);
}

public interface IEmbeddingService
{
    // Returns null when the AI provider is not available (the keyword fallback is used then).
    Task<float[]?> EmbedAsync(string text, CancellationToken ct = default);
}
