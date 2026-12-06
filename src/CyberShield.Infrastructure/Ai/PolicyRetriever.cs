using System.Text.RegularExpressions;
using CyberShield.Application.Abstractions;

namespace CyberShield.Infrastructure.Ai;

// RAG step 2: find the policy chunks that best match the question.
// Main way: cosine similarity between embeddings (calculated in C#).
// Fallback: keyword matching, when embeddings are missing or the AI provider is down.
public partial class PolicyRetriever(IPolicyRepository policies, IEmbeddingService embeddings) : IPolicyRetriever
{
    public async Task<IReadOnlyList<RetrievedChunk>> RetrieveAsync(string question, int top = 3, CancellationToken ct = default)
    {
        var chunks = await policies.GetAllChunksAsync(ct);
        if (chunks.Count == 0)
            return Array.Empty<RetrievedChunk>();

        var questionVector = await embeddings.EmbedAsync(question, ct);

        IEnumerable<RetrievedChunk> scored;
        if (questionVector is not null && chunks.Any(c => c.Chunk.Embedding.Length == questionVector.Length))
        {
            scored = chunks
                .Where(c => c.Chunk.Embedding.Length == questionVector.Length)
                .Select(c => ToResult(c.Chunk.Text, c.Chunk.ChunkIndex, c.DocumentTitle,
                    CosineSimilarity(questionVector, c.Chunk.Embedding)));
        }
        else
        {
            var words = Words(question);
            scored = chunks.Select(c => ToResult(c.Chunk.Text, c.Chunk.ChunkIndex, c.DocumentTitle,
                KeywordScore(words, c.Chunk.Text)));
        }

        return scored.Where(r => r.Score > 0).OrderByDescending(r => r.Score).Take(top).ToList();
    }

    // cos(a, b) = (a . b) / (|a| * |b|). 1 = same meaning, 0 = unrelated.
    public static double CosineSimilarity(float[] a, float[] b)
    {
        double dot = 0, normA = 0, normB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }
        return normA == 0 || normB == 0 ? 0 : dot / (Math.Sqrt(normA) * Math.Sqrt(normB));
    }

    // Share of question words that appear in the chunk.
    public static double KeywordScore(HashSet<string> questionWords, string chunkText)
    {
        if (questionWords.Count == 0) return 0;
        var chunkWords = Words(chunkText);
        return (double)questionWords.Count(chunkWords.Contains) / questionWords.Count;
    }

    private static HashSet<string> Words(string text) =>
        WordRegex().Matches(text.ToLowerInvariant()).Select(m => m.Value).Where(w => w.Length > 3).ToHashSet();

    private static RetrievedChunk ToResult(string text, int index, string title, double score) =>
        new(title, index, text, score);

    [GeneratedRegex(@"[a-z0-9]+")]
    private static partial Regex WordRegex();
}
