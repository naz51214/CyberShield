using CyberShield.Application.Abstractions;
using CyberShield.Application.Common;
using CyberShield.Application.Dtos;
using CyberShield.Domain.Entities;

namespace CyberShield.Application.Services;

public interface IPolicyService
{
    Task<PolicyDocumentDto> UploadAsync(Guid adminId, PolicyUploadRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<PolicyDocumentDto>> GetAllAsync(CancellationToken ct = default);
}

// RAG step 1: split the policy into ~500 character chunks, embed each chunk, save them.
public class PolicyService(
    IPolicyRepository policies,
    IUnitOfWork unitOfWork,
    ITextChunker chunker,
    IEmbeddingService embeddings,
    TimeProvider clock) : IPolicyService
{
    public const int MaxPolicyLength = 200_000;

    public async Task<PolicyDocumentDto> UploadAsync(Guid adminId, PolicyUploadRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            throw new ValidationException("The policy text is empty.");

        if (request.Text.Length > MaxPolicyLength)
            throw new ValidationException($"The policy can have at most {MaxPolicyLength} characters.");

        var document = PolicyDocument.Create(request.Title, adminId, clock.GetUtcNow().UtcDateTime);

        foreach (var text in chunker.Split(request.Text))
        {
            // If embedding fails the chunk is saved without a vector; the retriever then uses keyword matching.
            var vector = await embeddings.EmbedAsync(text, ct);
            document.AddChunk(text, vector);
        }

        await policies.AddAsync(document, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return new PolicyDocumentDto(document.Id, document.Title, document.UploadedAt, document.Chunks.Count);
    }

    public Task<IReadOnlyList<PolicyDocumentDto>> GetAllAsync(CancellationToken ct = default) =>
        policies.GetAllAsync(ct);
}
