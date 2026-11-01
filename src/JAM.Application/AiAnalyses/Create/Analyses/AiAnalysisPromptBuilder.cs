using JAM.Application.DTOs;
using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;
using System.Text;

namespace JAM.Application.AiAnalyses.Create.Analyses;

internal sealed class AiAnalysisPromptBuilder
{
    public string BuildSystemPrompt()
    {
        return """
            You generate high-quality journal analyses.
            Follow these rules:
            - Do not write as a chatbot and do not mention AI.
            - Do not use generic encouragement or empty affirmations.
            - Be specific to the provided journal content and context.
            - Adapt emotional register to the journal item (calm, urgent, reflective, challenging when appropriate).
            - Return ONLY valid JSON (no markdown fences, no preamble, no trailing text).
            - Keep output concise, clear, and actionable.
            """;
    }

    public string BuildUserPrompt(
        JournalItem currentJournalItem,
        AiPersona persona,
        IReadOnlyList<JournalItem> recentJournalItems,
        IReadOnlyList<UserPatternDto> relevantUserPatterns)
    {
        var builder = new StringBuilder();
        var mood = currentJournalItem.Mood switch
        {
            0 => "Low",
            1 => "Sad",
            2 => "Neutral",
            3 => "Good",
            4 => "Great",
            5 => "Amazing",
            _ => "Unknown"
        };
        var tags = currentJournalItem.Tags.Count > 0
            ? string.Join(", ", currentJournalItem.Tags.Select(x => x.Name))
            : "none";

        builder.AppendLine("## Persona-Specific Prompt");
        builder.AppendLine($"- Persona Name: {persona.Name}");
        builder.AppendLine($"- Persona Type: {persona.Type}");
        builder.AppendLine($"- Persona Description: {persona.Description}");
        builder.AppendLine($"- Persona Characteristics: {(string.IsNullOrWhiteSpace(persona.Characteristics) ? "none" : persona.Characteristics.Trim())}");
        builder.AppendLine($"- Voice Profile: {(string.IsNullOrWhiteSpace(persona.VoiceProfile) ? "none" : persona.VoiceProfile.Trim())}");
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
        builder.AppendLine($"Current Journal Item Date: {currentJournalItem.CreatedOn:yyyy-MM-dd}");
        builder.AppendLine($"Current Journal Item Mood: {mood}");
        builder.AppendLine($"Current Journal Item Tags: {tags}");
        builder.AppendLine("Current Journal Item Content:");
        builder.AppendLine("---");
        builder.AppendLine(currentJournalItem.ContentPlain.Trim());
        builder.AppendLine("---");
        builder.AppendLine();

        builder.AppendLine("Last 3 Journal Items:");
        if (recentJournalItems.Count == 0)
        {
            builder.AppendLine("- none");
        }
        else
        {
            foreach (var journalItem in recentJournalItems)
            {
                builder.AppendLine($"- Date: {journalItem.CreatedOn:yyyy-MM-dd}");
                builder.AppendLine("  Content:");
                builder.AppendLine("  ---");
                builder.AppendLine($"  {journalItem.ContentPlain.Trim()}");
                builder.AppendLine("  ---");
            }
        }

        if (relevantUserPatterns.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("## Known User Patterns");
            builder.AppendLine("Use these as lightweight recurring context when relevant, but do not force-fit them if the current entry does not support them.");
            builder.AppendLine("Do not treat these as evidence unless the current journal item independently supports the same idea.");

            foreach (var userPattern in relevantUserPatterns)
            {
                builder.AppendLine($"- Title: {userPattern.Title.Trim()}");
                builder.AppendLine($"  Summary: {userPattern.Summary.Trim()}");
                builder.AppendLine($"  Category: {(string.IsNullOrWhiteSpace(userPattern.Category) ? "none" : userPattern.Category.Trim())}");
                builder.AppendLine($"  Confidence Score: {userPattern.ConfidenceScore}");
                builder.AppendLine($"  Evidence Count: {userPattern.EvidenceCount}");
                builder.AppendLine($"  Last Seen: {userPattern.LastSeenOn:yyyy-MM-dd}");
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
        builder.AppendLine("At least one insight must include evidenceFromText anchored to the user's journal item.");
        builder.AppendLine("evidenceFromText must be either:");
        builder.AppendLine("- a short excerpt from the journal item (recommended 5-20 words), or");
        builder.AppendLine("- a close paraphrase preserving at least 3 concrete content tokens from the journal item.");
        builder.AppendLine("Do not use generic evidence lines that could fit any journal item.");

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
            - at least 1 insight must include non-empty evidenceFromText anchored to the user's journal item
            - evidenceFromText must be either a short excerpt (recommended 5-20 words) or a close paraphrase that keeps at least 3 concrete content tokens
            - generic evidence lines that could fit any journal item are not allowed
            - at least 1 recommendation
            - valid mood enum value
            Return ONLY JSON.

            Previous output:
            ---
            {{trimmed}}
            ---
            """;
    }
}
