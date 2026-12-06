using CyberShield.Application.Abstractions;
using CyberShield.Application.Dtos;
using CyberShield.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CyberShield.Infrastructure.Persistence.Repositories;

public class PolicyRepository(AppDbContext db) : IPolicyRepository
{
    public async Task AddAsync(PolicyDocument document, CancellationToken ct = default) =>
        await db.PolicyDocuments.AddAsync(document, ct);

    public async Task<IReadOnlyList<PolicyDocumentDto>> GetAllAsync(CancellationToken ct = default) =>
        await db.PolicyDocuments
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new PolicyDocumentDto(d.Id, d.Title, d.UploadedAt, d.Chunks.Count))
            .ToListAsync(ct);

    // All chunks with their document title, for RAG search (a company policy is small, so this is fine).
    public async Task<IReadOnlyList<(PolicyChunk Chunk, string DocumentTitle)>> GetAllChunksAsync(CancellationToken ct = default)
    {
        var rows = await db.PolicyChunks.AsNoTracking()
            .Join(db.PolicyDocuments, c => c.DocumentId, d => d.Id, (c, d) => new { Chunk = c, d.Title })
            .ToListAsync(ct);
        return rows.Select(r => (r.Chunk, r.Title)).ToList();
    }
}
