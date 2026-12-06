namespace CyberShield.Infrastructure.Ai;

// Read from the "Ai" config section. Ai:ApiKey comes from user-secrets / environment variables.
//
// Provider "Gemini" (default): Google's native Gemini API through Semantic Kernel's Google connector.
//   Works with the new Google "AQ." API keys (the OpenAI-compatible endpoint does NOT accept them).
// Provider "OpenAI": any OpenAI-compatible endpoint (Groq, OpenAI ...). Set Ai:Endpoint too.
public class AiOptions
{
    public const string SectionName = "Ai";

    public string Provider { get; set; } = "Gemini";
    public string Endpoint { get; set; } = "https://generativelanguage.googleapis.com/v1beta/openai/"; // only for Provider=OpenAI
    public string ApiKey { get; set; } = string.Empty;
    public string ChatModel { get; set; } = "gemini-3.5-flash-lite";
    public string EmbeddingModel { get; set; } = "gemini-embedding-001";

    // No key = offline mode: rule-based checker/analyzer and keyword search, so demos never fail.
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
    public bool IsGemini => Provider.Equals("Gemini", StringComparison.OrdinalIgnoreCase);
}
