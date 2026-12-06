using CyberShield.Infrastructure.Ai;
using CyberShield.Infrastructure.Security;

namespace CyberShield.Tests.Infrastructure;

// Tests for password hashing, text chunking and the RAG similarity math.
public class InfrastructureTests
{
    [Fact]
    public void PasswordHasher_VerifiesCorrectPassword_AndRejectsWrongOne()
    {
        var hasher = new Pbkdf2PasswordHasher();
        var hash = hasher.Hash("Password123");

        Assert.NotEqual("Password123", hash);          // never stored as plain text
        Assert.True(hasher.Verify("Password123", hash));
        Assert.False(hasher.Verify("wrong", hash));
    }

    [Fact]
    public void PasswordHasher_SamePassword_GivesDifferentHashes()
    {
        var hasher = new Pbkdf2PasswordHasher();
        Assert.NotEqual(hasher.Hash("abc12345"), hasher.Hash("abc12345")); // random salt
    }

    [Fact]
    public void TextChunker_KeepsChunksUnderLimit_AndLosesNoText()
    {
        var text = string.Join(" ", Enumerable.Range(1, 200).Select(i => $"Rule number {i} must be followed."));

        var chunks = new TextChunker().Split(text, 500);

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, c => Assert.True(c.Length <= 500));
        Assert.Contains("Rule number 200", string.Join(" ", chunks));
    }

    [Fact]
    public void CosineSimilarity_SameVector_IsOne_OppositeIsMinusOne()
    {
        Assert.Equal(1.0, PolicyRetriever.CosineSimilarity(new[] { 1f, 2f }, new[] { 1f, 2f }), 5);
        Assert.Equal(-1.0, PolicyRetriever.CosineSimilarity(new[] { 1f, 0f }, new[] { -1f, 0f }), 5);
    }

    [Fact]
    public void RuleBasedChecker_FindsTypicalPhishing()
    {
        var result = RuleBasedPhishingChecker.Check("URGENT: click here and enter your password immediately");

        Assert.True(result.IsPhishing);
        Assert.True(result.UsedFallback);
    }
}
