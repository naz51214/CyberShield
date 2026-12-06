using System.Text;
using System.Text.RegularExpressions;
using CyberShield.Application.Abstractions;

namespace CyberShield.Infrastructure.Ai;

// Splits the policy into chunks of about 500 characters.
// It first splits by paragraphs, then by sentences, so a chunk does not stop in the middle of a sentence.
public partial class TextChunker : ITextChunker
{
    public IReadOnlyList<string> Split(string text, int maxChunkLength = 500)
    {
        var chunks = new List<string>();
        var current = new StringBuilder();

        var sentences = Paragraphs().Split(text.Replace("\r\n", "\n"))
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .SelectMany(p => Sentences().Split(p.Trim()).Append("\n"));

        foreach (var raw in sentences)
        {
            var sentence = raw == "\n" ? "\n" : raw.Trim() + " ";

            // A very long sentence is cut into hard pieces.
            if (sentence.Length > maxChunkLength)
            {
                Flush();
                for (var i = 0; i < sentence.Length; i += maxChunkLength)
                    chunks.Add(sentence.Substring(i, Math.Min(maxChunkLength, sentence.Length - i)).Trim());
                continue;
            }

            if (current.Length + sentence.Length > maxChunkLength)
                Flush();

            current.Append(sentence);
        }

        Flush();
        return chunks;

        void Flush()
        {
            var value = current.ToString().Trim();
            if (value.Length > 0) chunks.Add(value);
            current.Clear();
        }
    }

    [GeneratedRegex(@"\n\s*\n")]
    private static partial Regex Paragraphs();

    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex Sentences();
}
