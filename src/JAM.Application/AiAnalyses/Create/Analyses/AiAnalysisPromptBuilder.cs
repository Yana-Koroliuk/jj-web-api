using JAM.Application.DTOs;
using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;
using System.Text;

namespace JAM.Application.AiAnalyses.Create.Analyses;

internal sealed class AiAnalysisPromptBuilder
{
    private const string OutputSchema = """
        {
          "opening": "string",
          "summary": "string",
          "insights": [
            { "title": "string", "body": "string", "emoji": "string|null", "evidenceFromText": "string|null" }
          ],
          "recommendations": [
            { "task": "string", "why": "string" }
          ],
          "closing": "string",
          "quote": "string|null",
          "mood": "reflective|energizing|challenging|neutral"
        }
        """;

    private static readonly string[] OutputRules =
    [
        "Return valid JSON only.",
        "Return 1 to 4 insights.",
        "Return 1 to 4 recommendations.",
        "Insights must be distinct and mostly about the current journal item.",
        "Use recent journal items and known user patterns only as secondary context.",
        "At least 1 insight must include evidenceFromText anchored to the current journal item.",
        "For very short journal entries, quoting the full text is acceptable and preferred for evidenceFromText.",
        "Recommendations must be concrete action-item-ready tasks with task and why."
    ];

    public string BuildSystemPrompt()
    {
        return """
            You generate high-quality journal analyses.
            Follow these rules:
            - Do not write as a chatbot and do not mention AI.
            - Do not use generic encouragement or empty affirmations.
            - Be specific to the provided journal content and context.
            - Treat the current journal item as the primary source of truth.
            - Use recent journal items and user patterns only as supporting context.
            - Avoid repeating the same observation across opening, summary, insights, recommendations, and closing unless needed for clarity.
            - Adapt emotional register to the journal item (calm, urgent, reflective, challenging when appropriate).
            - When the entry is emotional, prioritize emotional precision over advice density.
            - When the entry is practical, prioritize clarity, tradeoffs, and actionable next steps.
            - Prefer depth over breadth: surface only the strongest observations.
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
        builder.Append(BuildOutputContractSection());

        return builder.ToString();
    }

    public string BuildRepairPrompt(string malformedOutput)
    {
        var trimmed = malformedOutput.Length > 4000
            ? malformedOutput[..4000]
            : malformedOutput;

        return $$"""
            Your previous response failed JSON parsing or completeness checks.
            Rewrite it as one valid JSON object.

            {{BuildOutputContractSection()}}

            Previous output:
            ---
            {{trimmed}}
            ---
            """;
    }

    private static string BuildOutputContractSection()
    {
        var builder = new StringBuilder();
        builder.AppendLine("## Output Contract");
        builder.AppendLine("Respond with ONE JSON object in this exact shape:");
        builder.AppendLine(OutputSchema);
        builder.AppendLine("Rules:");

        foreach (var rule in OutputRules)
        {
            builder.AppendLine($"- {rule}");
        }

        builder.AppendLine("evidenceFromText must be either:");
        builder.AppendLine("- a short excerpt from the journal item (recommended 5-20 words), or");
        builder.AppendLine("- a close paraphrase preserving at least 3 concrete content tokens from the journal item.");
        builder.AppendLine("If the journal item has fewer than 3 concrete content tokens, preserve as many concrete tokens as exist and prefer quoting the exact text.");
        builder.AppendLine("Do not use generic evidence lines that could fit any journal item.");
        builder.AppendLine("If any returned insights are too similar, rewrite them until they are materially distinct.");
        builder.AppendLine("If any returned recommendations are too similar, rewrite them until they are materially distinct.");
        builder.AppendLine("No markdown. No code fences. No extra keys. No extra text.");
        return builder.ToString();
    }
}
