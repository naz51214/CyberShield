namespace CyberShield.Infrastructure.Ai;

// Read from the "Ai" config section. Ai:ApiKey comes from user-secrets.
// Default = Google Gemini through its OpenAI-compatible endpoint (has a free tier with chat + embeddings).
public class AiOptions
{
    public const string SectionName = "Ai";

    public string Endpoint { get; set; } = "https://generativelanguage.googleapis.com/v1beta/openai/";
    public string ApiKey { get; set; } = string.Empty;
    public string ChatModel { get; set; } = "gemini-2.5-flash";
    public string EmbeddingModel { get; set; } = "gemini-embedding-001";

    // No key = offline mode: rule-based checker/analyzer and keyword search, so demos never fail.
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}
