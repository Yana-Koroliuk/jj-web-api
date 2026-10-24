using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;
using System.Text;

namespace JAM.Application.AiAnalyses.Create;

public interface IAiAnalysisPromptBuilder
{
    string BuildSystemPrompt();
    string BuildUserPrompt(JournalItem currentEntry, IReadOnlyCollection<JournalItem> previousEntries, AiPersona persona);
    string BuildRepairPrompt(string malformedOutput);
}

public sealed class AiAnalysisPromptBuilder : IAiAnalysisPromptBuilder
{
    public string BuildSystemPrompt()
    {
        return """
            You generate high-quality journal analyses for JAM.
            Follow these rules:
            - Do not write as a chatbot and do not mention AI.
            - Do not use generic encouragement or empty affirmations.
            - Be specific to the provided journal content and context.
            - Adapt emotional register to the entry (calm, urgent, reflective, challenging when appropriate).
            - Return ONLY valid JSON (no markdown fences, no preamble, no trailing text).
            - Keep output concise, clear, and actionable.
            """;
    }

    public string BuildUserPrompt(JournalItem currentEntry, IReadOnlyCollection<JournalItem> previousEntries, AiPersona persona)
    {
        var builder = new StringBuilder();
        var mood = GetMoodLabel(currentEntry.Mood);
        var tags = currentEntry.Tags.Count > 0
            ? string.Join(", ", currentEntry.Tags.Select(x => x.Name))
            : "none";

        builder.AppendLine("## Persona-Specific Prompt");
        builder.AppendLine($"- Persona Name: {persona.Name}");
        builder.AppendLine($"- Persona Type: {persona.Type}");
        builder.AppendLine($"- Persona Description: {persona.Description}");
        builder.AppendLine($"- Persona Characteristics: {Coalesce(persona.Characteristics)}");
        builder.AppendLine($"- Voice Profile: {Coalesce(persona.VoiceProfile)}");
        builder.AppendLine();

        if (persona.Type == AiPersonaType.Inspired)
        {
            builder.AppendLine("Inspired persona requirements:");
            builder.AppendLine("- Sound distinctly like the persona's worldview and communication rhythm.");
            builder.AppendLine("- Include one short analogy or quote-like line that feels authentic to this persona.");
            builder.AppendLine("- Avoid bland assistant wording and avoid modern generic corporate coaching language.");
            builder.AppendLine();
        }

        builder.AppendLine("## Context Block");
        builder.AppendLine($"Current Entry Date: {currentEntry.CreatedOn:yyyy-MM-dd}");
        builder.AppendLine($"Current Entry Title (derived): {DeriveTitle(currentEntry.ContentPlain)}");
        builder.AppendLine($"Current Entry Mood: {mood}");
        builder.AppendLine($"Current Entry Tags: {tags}");
        builder.AppendLine("Current Entry Content:");
        builder.AppendLine("---");
        builder.AppendLine(currentEntry.ContentPlain.Trim());
        builder.AppendLine("---");
        builder.AppendLine();

        builder.AppendLine("Last 3 Entries:");
        if (previousEntries.Count == 0)
        {
            builder.AppendLine("- none");
        }
        else
        {
            foreach (var entry in previousEntries)
            {
                builder.AppendLine($"- Date: {entry.CreatedOn:yyyy-MM-dd}");
                builder.AppendLine($"  Title: {DeriveTitle(entry.ContentPlain)}");
                builder.AppendLine($"  Excerpt: {DeriveExcerpt(entry.ContentPlain, 200)}");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Output Format Reminder");
        builder.AppendLine("Respond with ONE JSON object in this exact shape:");
        builder.AppendLine("""
            {
              "opening": "string",
              "summary": "string",
              "insights": [
                { "title": "string", "body": "string", "emoji": "string|null", "evidenceFromText": "string|null" }
              ],
              "recommendations": [
                { "title": "string", "body": "string" }
              ],
              "closing": "string",
              "quote": "string|null",
              "mood": "reflective|energizing|challenging|neutral"
            }
            """);
        builder.AppendLine("No markdown. No code fences. No extra keys. No extra text.");
        builder.AppendLine("At least one insight must include evidenceFromText anchored to the user's entry.");
        builder.AppendLine("evidenceFromText must be either:");
        builder.AppendLine("- a short excerpt from the entry (recommended 5-20 words), or");
        builder.AppendLine("- a close paraphrase preserving at least 3 concrete content tokens from the entry.");
        builder.AppendLine("Do not use generic evidence lines that could fit any journal entry.");

        return builder.ToString();
    }

    public string BuildRepairPrompt(string malformedOutput)
    {
        var trimmed = malformedOutput.Length > 4000
            ? malformedOutput[..4000]
            : malformedOutput;

        return $$"""
            Your previous response failed JSON parsing or completeness checks.
            Rewrite it as one valid JSON object using this schema exactly:
            {
              "opening": "string",
              "summary": "string",
              "insights": [
                { "title": "string", "body": "string", "emoji": "string|null", "evidenceFromText": "string|null" }
              ],
              "recommendations": [
                { "title": "string", "body": "string" }
              ],
              "closing": "string",
              "quote": "string|null",
              "mood": "reflective|energizing|challenging|neutral"
            }
            Validation requirements:
            - opening, summary, closing must be present and non-empty
            - at least 2 insights
            - at least 1 insight must include non-empty evidenceFromText anchored to the user's entry
            - evidenceFromText must be either a short excerpt (recommended 5-20 words) or a close paraphrase that keeps at least 3 concrete content tokens
            - generic evidence lines that could fit any entry are not allowed
            - at least 1 recommendation
            - valid mood enum value
            Return ONLY JSON.

            Previous output:
            ---
            {{trimmed}}
            ---
            """;
    }

    private static string DeriveTitle(string content)
    {
        var firstLine = content
            .Split('\n')
            .Select(x => x.Trim())
            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

        if (string.IsNullOrWhiteSpace(firstLine))
        {
            return "Journal Entry";
        }

        return firstLine.Length > 80
            ? $"{firstLine[..80].TrimEnd()}..."
            : firstLine;
    }

    private static string DeriveExcerpt(string content, int maxChars)
    {
        var normalized = content.ReplaceLineEndings(" ").Trim();
        if (normalized.Length <= maxChars)
        {
            return normalized;
        }

        return $"{normalized[..maxChars].TrimEnd()}...";
    }

    private static string Coalesce(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "none" : value.Trim();
    }

    private static string GetMoodLabel(int? mood)
    {
        return mood switch
        {
            0 => "Low",
            1 => "Sad",
            2 => "Neutral",
            3 => "Good",
            4 => "Great",
            5 => "Amazing",
            _ => "Unknown"
        };
    }
}
