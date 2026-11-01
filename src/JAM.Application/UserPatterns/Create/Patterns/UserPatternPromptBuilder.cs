using System.Text;
using JAM.Domain.JournalItems;

namespace JAM.Application.UserPatterns.Create.Patterns;

internal sealed class UserPatternPromptBuilder
{
    public string BuildSystemPrompt()
    {
        return """
            You extract durable user patterns.
            Follow these rules:
            - Return ONLY valid JSON.
            - Infer only repeated behavioral or emotional patterns.
            - Never infer a pattern from a single journal item.
            - Never return more than 2 array items.
            - Never cite a journal item ID that was not provided.
            - Never fabricate evidence.
            - If repeated evidence is weak, ambiguous, or generic, return [].
            - Keep titles concrete, specific, and non-therapeutic.
            - Avoid generic self-help abstractions.
            """;
    }

    public string BuildUserPrompt(JournalItem currentJournalItem, IReadOnlyCollection<JournalItem> journalItems)
    {
        var builder = new StringBuilder();

        builder.AppendLine("## Current Journal Item");
        builder.AppendLine($"Current Journal Item Id: {currentJournalItem.Id}");
        builder.AppendLine($"Current Journal Id: {currentJournalItem.JournalId}");
        builder.AppendLine($"Current Journal Item Date: {currentJournalItem.CreatedOn:yyyy-MM-dd}");
        builder.AppendLine("Current Journal Item Content:");
        builder.AppendLine("---");
        builder.AppendLine(currentJournalItem.ContentPlain.Trim());
        builder.AppendLine("---");
        builder.AppendLine();

        builder.AppendLine("## Journal Item Corpus");
        var wroteAny = false;

        foreach (var journalItem in journalItems)
        {
            wroteAny = true;
            builder.AppendLine($"- Journal Item Id: {journalItem.Id}");
            builder.AppendLine($"  Journal Id: {journalItem.JournalId}");
            builder.AppendLine($"  Date: {journalItem.CreatedOn:yyyy-MM-dd}");
            builder.AppendLine("  Content:");
            builder.AppendLine("  ---");
            builder.AppendLine($"  {journalItem.ContentPlain.Trim()}");
            builder.AppendLine("  ---");
        }

        if (!wroteAny)
        {
            builder.AppendLine("- none");
        }
        builder.AppendLine();

        builder.AppendLine("## Output Format");
        builder.AppendLine("Respond with one JSON array using this exact shape:");
        builder.AppendLine("""
            [
              {
                "title": "string",
                "summary": "string",
                "category": "string|null",
                "confidenceScore": 0,
                "evidence": [
                  {
                    "journalItemId": 123,
                    "excerpt": "string",
                    "signalType": "exactExcerpt|closeParaphrase",
                    "strength": 0
                  }
                ]
              }
            ]
            """);
        builder.AppendLine("Constraints:");
        builder.AppendLine("- The array must have 0 to 2 items.");
        builder.AppendLine("- Each candidate must cite evidence from 2 or 3 distinct journal items.");
        builder.AppendLine("- If you cannot cite evidence from multiple journal items, return [].");
        builder.AppendLine("- No markdown. No prose. No extra keys.");

        return builder.ToString();
    }
}
