using CyberShield.Domain.Exceptions;

namespace CyberShield.Domain.Entities;

public class PolicyDocument
{
    private PolicyDocument() { }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public Guid UploadedById { get; private set; }
    public DateTime UploadedAt { get; private set; }
    public List<PolicyChunk> Chunks { get; private set; } = new();

    public static PolicyDocument Create(string title, Guid uploadedById, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Policy title is required.");

        return new PolicyDocument
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            UploadedById = uploadedById,
            UploadedAt = now
        };
    }

    public void AddChunk(string text, float[] embedding)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Chunk text is required.");

        Chunks.Add(PolicyChunk.Create(Id, Chunks.Count, text, embedding));
    }
}
