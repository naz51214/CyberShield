namespace CyberShield.Application.Dtos;

public record PolicyUploadRequest(string Title, string Text);

public record PolicyDocumentDto(Guid Id, string Title, DateTime UploadedAt, int ChunkCount);
