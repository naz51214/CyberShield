namespace CyberShield.Domain.Entities;

public class PolicyChunk
{
    private PolicyChunk() { }

    public Guid Id { get; private set; }
    public Guid DocumentId { get; private set; }
    public int ChunkIndex { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public float[] Embedding { get; private set; } = Array.Empty<float>();

    public static PolicyChunk Create(Guid documentId, int chunkIndex, string text, float[] embedding) =>
        new()
        {
            Id = Guid.NewGuid(),
            DocumentId = documentId,
            ChunkIndex = chunkIndex,
            Text = text,
            Embedding = embedding
        };
}
