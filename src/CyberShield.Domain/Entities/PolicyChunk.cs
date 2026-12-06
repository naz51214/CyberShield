namespace CyberShield.Domain.Entities;

// One piece (about 500 characters) of the company policy, with its embedding vector for RAG search.
public class PolicyChunk
{
    private PolicyChunk() { } // EF Core needs an empty constructor

    public Guid Id { get; private set; }
    public Guid DocumentId { get; private set; }
    public int ChunkIndex { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public float[] Embedding { get; private set; } = Array.Empty<float>(); // empty if embeddings failed (keyword fallback)

    internal static PolicyChunk Create(Guid documentId, int chunkIndex, string text, float[]? embedding) =>
        new()
        {
            Id = Guid.NewGuid(),
            DocumentId = documentId,
            ChunkIndex = chunkIndex,
            Text = text.Trim(),
            Embedding = embedding ?? Array.Empty<float>()
        };
}
