using CyberShield.Domain.Entities;
using CyberShield.Domain.Enums;
using CyberShield.Domain.Exceptions;

namespace CyberShield.Tests.Domain;

// Tests for the User and PolicyDocument create rules.
public class UserAndPolicyTests
{
    private static readonly DateTime Now = new(2026, 12, 6, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void User_Create_NormalizesEmail()
    {
        var user = User.Create("Ali Khan", "  Ali@Example.COM ", "hash", UserRole.Employee, Now);

        Assert.Equal("ali@example.com", user.Email);
        Assert.Equal(UserRole.Employee, user.Role);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void User_Create_InvalidEmail_Throws(string email)
    {
        Assert.Throws<DomainException>(() => User.Create("Ali", email, "hash", UserRole.Employee, Now));
    }

    [Fact]
    public void Policy_AddChunk_NumbersChunksInOrder()
    {
        var doc = PolicyDocument.Create("Security Policy", Guid.NewGuid(), Now);

        doc.AddChunk("First part", new[] { 0.1f });
        doc.AddChunk("Second part", null);

        Assert.Equal(2, doc.Chunks.Count);
        Assert.Equal(0, doc.Chunks[0].ChunkIndex);
        Assert.Equal(1, doc.Chunks[1].ChunkIndex);
        Assert.Equal(doc.Id, doc.Chunks[1].DocumentId);
        Assert.Empty(doc.Chunks[1].Embedding);
    }

    [Fact]
    public void Policy_AddChunk_EmptyText_Throws()
    {
        var doc = PolicyDocument.Create("Security Policy", Guid.NewGuid(), Now);

        Assert.Throws<DomainException>(() => doc.AddChunk(" ", null));
    }
}
