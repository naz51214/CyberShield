using System.Text.Json;
using System.Text.Json.Serialization;

namespace CyberShield.Infrastructure.Ai;

// Helpers to read the JSON answer of the model (models sometimes wrap it in ```json ... ```).
public static class AiJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static T Parse<T>(string modelOutput)
    {
        var start = modelOutput.IndexOf('{');
        var end = modelOutput.LastIndexOf('}');
        if (start < 0 || end <= start)
            throw new FormatException("The AI answer did not contain JSON.");

        return JsonSerializer.Deserialize<T>(modelOutput[start..(end + 1)], Options)
            ?? throw new FormatException("The AI answer was empty.");
    }

    public static string PolicyContext(IReadOnlyList<CyberShield.Application.Abstractions.RetrievedChunk> chunks) =>
        chunks.Count == 0
            ? "(No company policy has been uploaded.)"
            : string.Join("\n\n", chunks.Select(c => $"[{c.Label}]\n{c.Text}"));
}
