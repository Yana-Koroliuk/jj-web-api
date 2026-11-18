using Microsoft.Extensions.AI;
using System.Text.Json;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace JAM.IntegrationTests.Abstractions;

internal sealed class FakeChatClient : IChatClient
{
    public static Action<string>? OnExtractionPromptBuilt { get; set; }
    public static Action<string>? OnAnalysisPromptBuilt { get; set; }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var combined = string.Join('\n', messages.Select(x => x.Text));
        var response = BuildResponse(messages);

        if (response.ThrowProviderException)
        {
            throw new InvalidOperationException("Fake provider exception");
        }

        if (response.DelayMs > 0)
        {
            await Task.Delay(response.DelayMs, cancellationToken);
        }

        if (combined.Contains("[FORCE_STREAM_SPLIT_WORD_BOUNDARY]", StringComparison.Ordinal))
        {
            var chunks = response.Content.Split("a 2-minute", StringSplitOptions.None);

            for (var index = 0; index < chunks.Length; index++)
            {
                if (!string.IsNullOrEmpty(chunks[index]))
                {
                    yield return new ChatResponseUpdate(ChatRole.Assistant, chunks[index]);
                }

                if (index < chunks.Length - 1)
                {
                    yield return new ChatResponseUpdate(ChatRole.Assistant, "a");
                    yield return new ChatResponseUpdate(ChatRole.Assistant, "2-minute");
                }
            }

            yield break;
        }

        yield return new ChatResponseUpdate(ChatRole.Assistant, response.Content);
        await Task.CompletedTask;
    }

    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var response = BuildResponse(messages);

        if (response.ThrowProviderException)
        {
            throw new InvalidOperationException("Fake provider exception");
        }

        if (response.DelayMs > 0)
        {
            await Task.Delay(response.DelayMs, cancellationToken);
        }

        var chatResponse = new ChatResponse(
            new ChatMessage(ChatRole.Assistant, response.Content));

        return chatResponse;
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }

    private static (bool ThrowProviderException, string Content, int DelayMs) BuildResponse(IEnumerable<ChatMessage> messages)
    {
        var combined = string.Join('\n', messages.Select(x => x.Text));
        var isExtraction = combined.Contains("You extract durable user patterns.", StringComparison.Ordinal);

        if (isExtraction)
        {
            return BuildExtractionResponse(combined);
        }

        var isRepair = combined.Contains("failed JSON parsing", StringComparison.OrdinalIgnoreCase);
        if (!isRepair)
        {
            OnAnalysisPromptBuilt?.Invoke(combined);
        }

        var evidenceAnchor = DeriveEvidenceAnchor(combined);

        if (combined.Contains("[FORCE_PROVIDER_EXCEPTION]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: true, Content: string.Empty, DelayMs: 0);
        }

        if (combined.Contains("[FORCE_EMPTY_RESPONSE_ALWAYS]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: "   ", DelayMs: 0);
        }

        if (combined.Contains("[FORCE_INVALID_JSON_ALWAYS]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: "{ bad json", DelayMs: 0);
        }

        if (combined.Contains("[FORCE_INVALID_JSON_ONCE_THEN_VALID]", StringComparison.Ordinal))
        {
            return isRepair
                ? (ThrowProviderException: false, Content: BuildDefaultValidJson(evidenceAnchor), DelayMs: 0)
                : (ThrowProviderException: false, Content: "{ malformed", DelayMs: 0);
        }

        if (combined.Contains("[FORCE_MARKDOWN_WRAPPED_JSON]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildMarkdownWrappedJson(evidenceAnchor), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_SLOW_STREAM_FOR_CANCELLATION]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildDefaultValidJson(evidenceAnchor), DelayMs: 800);
        }

        if (combined.Contains("[FORCE_GENERIC_EVIDENCE]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildGenericEvidenceJson(), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_MISSING_EVIDENCE]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildMissingEvidenceJson(), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_PARAPHRASE_EVIDENCE]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildParaphraseValidJson(evidenceAnchor), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_LEGACY_RECOMMENDATION_SHAPE]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildLegacyRecommendationShapeJson(evidenceAnchor), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_SHORT_ENTRY_PARAPHRASE]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildShortJournalItemParaphraseValidJson(evidenceAnchor), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_SINGLE_INSIGHT]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildSingleInsightJson(evidenceAnchor), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_FOUR_INSIGHTS_AND_RECOMMENDATIONS]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildFourInsightsAndRecommendationsJson(evidenceAnchor), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_MULTILINGUAL_EVIDENCE]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildMultilingualValidJson(evidenceAnchor), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_NO_INSIGHTS]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildNoInsightsJson(), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_TOO_MANY_INSIGHTS]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildTooManyInsightsJson(evidenceAnchor), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_DUPLICATE_INSIGHTS]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildDuplicateInsightsJson(evidenceAnchor), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_NO_RECOMMENDATIONS]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildNoRecommendationsJson(evidenceAnchor), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_TOO_MANY_RECOMMENDATIONS]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildTooManyRecommendationsJson(evidenceAnchor), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_DUPLICATE_RECOMMENDATIONS]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildDuplicateRecommendationsJson(evidenceAnchor), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_SINGLE_RECOMMENDATION]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildSingleRecommendationJson(evidenceAnchor), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_RECOMMENDATION_WEAK_TASK]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildWeakRecommendationTaskJson(evidenceAnchor), DelayMs: 0);
        }

        if (combined.Contains("[FORCE_STREAM_SPLIT_WORD_BOUNDARY]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildStreamSplitWordBoundaryJson(evidenceAnchor), DelayMs: 0);
        }

        if (combined.Contains("Persona Type: Inspired", StringComparison.OrdinalIgnoreCase))
        {
            return (ThrowProviderException: false, Content: BuildInspiredValidJson(evidenceAnchor), DelayMs: 0);
        }

        return (ThrowProviderException: false, Content: BuildDefaultValidJson(evidenceAnchor), DelayMs: 0);
    }

    private static string BuildDefaultValidJson(string evidenceAnchor)
    {
        var evidenceJson = JsonSerializer.Serialize(evidenceAnchor);

        return $$"""
            {
              "opening": "Let's examine this with clarity and intention.",
              "summary": "You captured a meaningful moment with strong emotional context and clear personal stakes.",
              "insights": [
                { "title": "Emotion is explicit", "body": "Your entry clearly signals how you are feeling and why it matters right now.", "emoji": "🧠", "evidenceFromText": {{evidenceJson}} },
                { "title": "Direction is possible", "body": "There is enough concrete detail here to define a practical next move.", "emoji": "🧭", "evidenceFromText": null }
              ],
              "recommendations": [
                { "task": "Write down one next action for today", "why": "Naming the next move makes the current entry easier to act on immediately." },
                { "task": "Block ten minutes to start it today", "why": "A small scheduled start lowers the friction described in the current entry." }
              ],
              "closing": "Consistency will turn this reflection into progress.",
              "quote": "Clarity begins where avoidance ends.",
              "mood": "reflective"
            }
            """;
    }

    private static string BuildInspiredValidJson(string evidenceAnchor)
    {
        var evidenceJson = JsonSerializer.Serialize(evidenceAnchor);

        return $$"""
            {
              "opening": "Simplicity reveals what truly matters.",
              "summary": "Your entry points to a core tension between what is essential and what is noise.",
              "insights": [
                { "title": "Signal over noise", "body": "You already know where focus should go, even if distractions are loud.", "emoji": "⚡", "evidenceFromText": {{evidenceJson}} },
                { "title": "Identity-level choice", "body": "The decision here is less about tasks and more about the standards you choose to embody.", "emoji": "🎯", "evidenceFromText": null }
              ],
              "recommendations": [
                { "task": "Ship one meaningful step today", "why": "A visible move turns the current tension into measurable progress." },
                { "task": "Remove one obvious distraction before you begin", "why": "Protecting focus reinforces the standard the entry is pointing toward." }
              ],
              "closing": "Make the next move undeniable.",
              "quote": "Great work is a thousand small refusals to accept average.",
              "mood": "challenging"
            }
            """;
    }

    private static string BuildGenericEvidenceJson()
    {
        const string genericEvidence = "I feel stressed and need direction right now.";
        var evidenceJson = JsonSerializer.Serialize(genericEvidence);

        return $$"""
            {
              "opening": "Let's review this clearly.",
              "summary": "You described pressure and uncertainty in a way that suggests a practical next step is needed.",
              "insights": [
                { "title": "Pressure is present", "body": "Your entry reflects a real sense of strain.", "emoji": "🧠", "evidenceFromText": {{evidenceJson}} },
                { "title": "Action can reduce noise", "body": "A short concrete move can reduce uncertainty quickly.", "emoji": "🧭", "evidenceFromText": null }
              ],
              "recommendations": [
                { "task": "Choose one step you can finish today", "why": "A completed step reduces the uncertainty described in the current entry." },
                { "task": "Write down what is making the situation feel unclear", "why": "Naming the uncertainty makes the pressure in the entry easier to address." }
              ],
              "closing": "A clear first move is enough for today.",
              "quote": null,
              "mood": "reflective"
            }
            """;
    }

    private static string BuildMissingEvidenceJson()
    {
        return """
            {
              "opening": "Let's review this clearly.",
              "summary": "There is enough detail to start with one practical move.",
              "insights": [
                { "title": "Pressure is present", "body": "Your entry reflects strain and uncertainty.", "emoji": "🧠", "evidenceFromText": null },
                { "title": "Action can reduce noise", "body": "A short concrete step can reduce uncertainty quickly.", "emoji": "🧭", "evidenceFromText": "   " }
              ],
              "recommendations": [
                { "task": "Choose one step you can finish today", "why": "A completed step reduces the uncertainty described in the current entry." },
                { "task": "Write down what still feels unresolved", "why": "Naming the unresolved part makes the current pressure more concrete." }
              ],
              "closing": "A clear first move is enough for today.",
              "quote": null,
              "mood": "reflective"
            }
            """;
    }

    private static string BuildParaphraseValidJson(string evidenceAnchor)
    {
        var paraphraseEvidence = DeriveParaphraseEvidence(evidenceAnchor);
        var evidenceJson = JsonSerializer.Serialize(paraphraseEvidence);

        return $$"""
            {
              "opening": "Let's examine what your entry is signaling.",
              "summary": "You gave enough concrete detail to identify the central pressure and pick a useful next move.",
              "insights": [
                { "title": "Core pressure is explicit", "body": "The entry names a concrete friction point instead of staying abstract.", "emoji": "🧠", "evidenceFromText": {{evidenceJson}} },
                { "title": "Momentum is available", "body": "You have enough context to act quickly without waiting for perfect clarity.", "emoji": "🧭", "evidenceFromText": null }
              ],
              "recommendations": [
                { "task": "Write one immediate step to take today", "why": "Naming one step turns the current friction into usable momentum." },
                { "task": "Set a ten-minute timer and begin", "why": "A defined start lowers the friction named in the entry." }
              ],
              "closing": "Clarity grows when action follows reflection.",
              "quote": "Small committed steps beat perfect plans.",
              "mood": "reflective"
            }
            """;
    }

    private static string BuildShortJournalItemParaphraseValidJson(string evidenceAnchor)
    {
        var paraphraseEvidence = $"{evidenceAnchor} anchor".Trim();
        var evidenceJson = JsonSerializer.Serialize(paraphraseEvidence);

        return $$"""
            {
              "opening": "Even a very short note can still reveal a useful signal.",
              "summary": "This entry is brief, but it still gives enough context to ground an observation in your own words.",
              "insights": [
                { "title": "A concrete anchor exists", "body": "The note includes a direct phrase that can be used as reliable evidence.", "emoji": "🧩", "evidenceFromText": {{evidenceJson}} },
                { "title": "Brevity still carries intent", "body": "Short entries often reflect a mood or signal without full elaboration.", "emoji": "🪶", "evidenceFromText": null }
              ],
              "recommendations": [
                { "task": "Add one clarifying detail to this note", "why": "One extra sentence will make the current entry easier to use later." },
                { "task": "Name the feeling or topic behind the note", "why": "A label will make this short entry easier to interpret when you revisit it." }
              ],
              "closing": "A short entry is still worth reflecting on when the evidence stays grounded.",
              "quote": null,
              "mood": "neutral"
            }
            """;
    }

    private static string BuildSingleInsightJson(string evidenceAnchor)
    {
        var evidenceJson = JsonSerializer.Serialize(evidenceAnchor);

        return $$"""
            {
              "opening": "Let's focus on the strongest signal in this entry.",
              "summary": "The note is specific enough to support one grounded observation and a practical next move.",
              "insights": [
                { "title": "Pressure is visible", "body": "The entry names a concrete source of strain instead of staying abstract.", "emoji": "🧠", "evidenceFromText": {{evidenceJson}} }
              ],
              "recommendations": [
                { "task": "Write one next step for today", "why": "Naming the next move turns the entry into something actionable." },
                { "task": "Set a ten-minute start time", "why": "A short defined start lowers the friction described in the note." }
              ],
              "closing": "One sharp observation is enough when it is grounded in the text.",
              "quote": null,
              "mood": "reflective"
            }
            """;
    }

    private static string BuildFourInsightsAndRecommendationsJson(string evidenceAnchor)
    {
        var evidenceJson = JsonSerializer.Serialize(evidenceAnchor);

        return $$"""
            {
              "opening": "Let's work through the strongest layers of this entry.",
              "summary": "The note has enough specificity to support several distinct observations and a small set of practical responses.",
              "insights": [
                { "title": "Pressure is explicit", "body": "The entry names a concrete source of current tension.", "emoji": "🧠", "evidenceFromText": {{evidenceJson}} },
                { "title": "Avoidance is present", "body": "Some part of the note suggests hesitation around engaging the problem directly.", "emoji": "🪫", "evidenceFromText": null },
                { "title": "A decision point exists", "body": "The situation is developed enough that a clear next move is available.", "emoji": "🧭", "evidenceFromText": null },
                { "title": "Momentum can be rebuilt", "body": "A short sequence of concrete actions would reduce uncertainty quickly.", "emoji": "⚙️", "evidenceFromText": null }
              ],
              "recommendations": [
                { "task": "Write one next step you can finish today", "why": "A specific step reduces the pressure described in the entry." },
                { "task": "Block ten minutes to begin it", "why": "A short scheduled start lowers the friction around beginning." },
                { "task": "Name the main obstacle in one sentence", "why": "Making the obstacle explicit clarifies what needs to change next." },
                { "task": "Remove one distraction before you start", "why": "Reducing noise makes the next action more likely to happen." }
              ],
              "closing": "A few clear observations are useful when each one leads toward action.",
              "quote": null,
              "mood": "reflective"
            }
            """;
    }

    private static string BuildLegacyRecommendationShapeJson(string evidenceAnchor)
    {
        var evidenceJson = JsonSerializer.Serialize(evidenceAnchor);

        return $$"""
            {
              "opening": "Let's examine what your entry is signaling.",
              "summary": "You gave enough concrete detail to identify the central pressure and choose a useful next move.",
              "insights": [
                { "title": "Core pressure is explicit", "body": "The entry names a concrete friction point instead of staying abstract.", "emoji": "🧠", "evidenceFromText": {{evidenceJson}} },
                { "title": "Momentum is available", "body": "You have enough context to act without waiting for perfect clarity.", "emoji": "🧭", "evidenceFromText": null }
              ],
              "recommendations": [
                { "title": "Write one immediate step", "body": "Naming one step turns the current friction into usable momentum." },
                { "title": "Block ten minutes to start", "body": "A short time block lowers the friction described in the current entry." }
              ],
              "closing": "Clarity grows when action follows reflection.",
              "quote": "Small committed steps beat perfect plans.",
              "mood": "reflective"
            }
            """;
    }

    private static string BuildMarkdownWrappedJson(string evidenceAnchor)
    {
        return $$"""
            ```json
            {{BuildDefaultValidJson(evidenceAnchor)}}
            ```
            """;
    }

    private static string BuildMultilingualValidJson(string evidenceAnchor)
    {
        var evidenceJson = JsonSerializer.Serialize(evidenceAnchor);

        return $$"""
            {
              "opening": "Let's read this with care and precision.",
              "summary": "Your note contains a concrete emotional anchor and enough detail to choose a focused next action.",
              "insights": [
                { "title": "Anchor is concrete", "body": "The entry gives a specific phrase that grounds this reflection in your own words.", "emoji": "🧩", "evidenceFromText": {{evidenceJson}} },
                { "title": "Direction is actionable", "body": "A small, immediate action can reduce uncertainty and restore momentum.", "emoji": "🛠️", "evidenceFromText": null }
              ],
              "recommendations": [
                { "task": "Take one five-minute step tied to this entry", "why": "A small move will turn the current entry into momentum." },
                { "task": "Write one sentence that names the next conversation or decision", "why": "Naming it makes the tension in the entry easier to work with." }
              ],
              "closing": "Grounded reflection plus one small action is enough for now.",
              "quote": null,
              "mood": "reflective"
            }
            """;
    }

    private static string BuildNoInsightsJson()
    {
        return """
            {
              "opening": "Let's examine this carefully.",
              "summary": "The entry contains useful detail.",
              "insights": [],
              "recommendations": [
                { "task": "Write one next step for today", "why": "A named step makes the entry actionable." },
                { "task": "Schedule ten minutes to start", "why": "A short start reduces resistance." }
              ],
              "closing": "A practical move is enough for now.",
              "quote": null,
              "mood": "reflective"
            }
            """;
    }

    private static string BuildTooManyInsightsJson(string evidenceAnchor)
    {
        var evidenceJson = JsonSerializer.Serialize(evidenceAnchor);

        return $$"""
            {
              "opening": "Let's examine this carefully.",
              "summary": "The entry contains enough detail for multiple observations.",
              "insights": [
                { "title": "Pressure is visible", "body": "The note describes strain directly.", "emoji": "🧠", "evidenceFromText": {{evidenceJson}} },
                { "title": "Avoidance appears", "body": "The note suggests hesitation around the issue.", "emoji": "🪫", "evidenceFromText": null },
                { "title": "A decision exists", "body": "The issue is concrete enough for action.", "emoji": "🧭", "evidenceFromText": null },
                { "title": "Momentum is possible", "body": "A short next step would help quickly.", "emoji": "⚙️", "evidenceFromText": null },
                { "title": "Reflection is active", "body": "The note shows active self-observation.", "emoji": "🪞", "evidenceFromText": null }
              ],
              "recommendations": [
                { "task": "Write one next step for today", "why": "A named step makes the entry actionable." },
                { "task": "Schedule ten minutes to start", "why": "A short start reduces resistance." }
              ],
              "closing": "A practical move is enough for now.",
              "quote": null,
              "mood": "reflective"
            }
            """;
    }

    private static string BuildDuplicateInsightsJson(string evidenceAnchor)
    {
        var evidenceJson = JsonSerializer.Serialize(evidenceAnchor);

        return $$"""
            {
              "opening": "Let's examine this carefully.",
              "summary": "The entry points to a specific pressure point that should be addressed directly.",
              "insights": [
                { "title": "Pressure is building", "body": "Your entry points to a concrete pressure point that is shaping how you feel right now.", "emoji": "🧠", "evidenceFromText": {{evidenceJson}} },
                { "title": "Pressure is building", "body": "Your entry points to a concrete pressure point that is shaping how you feel right now.", "emoji": "🧠", "evidenceFromText": {{evidenceJson}} }
              ],
              "recommendations": [
                { "task": "Write down one direct response for today", "why": "A single response prevents the current pressure from staying undefined." },
                { "task": "Choose a time to act on it today", "why": "Putting it on the calendar makes the response more likely to happen." }
              ],
              "closing": "Specific reflection only helps if it leads to a clear move.",
              "quote": null,
              "mood": "reflective"
            }
            """;
    }

    private static string BuildDuplicateRecommendationsJson(string evidenceAnchor)
    {
        var evidenceJson = JsonSerializer.Serialize(evidenceAnchor);

        return $$"""
            {
              "opening": "Let's examine this carefully.",
              "summary": "The entry is specific enough to ground action.",
              "insights": [
                { "title": "Pressure is visible", "body": "You name a clear source of strain instead of staying abstract.", "emoji": "🧠", "evidenceFromText": {{evidenceJson}} },
                { "title": "Momentum is possible", "body": "A practical step would reduce uncertainty quickly.", "emoji": "🧭", "evidenceFromText": null }
              ],
              "recommendations": [
                { "task": "Write one next step for today", "why": "Naming one step reduces the pressure in the current entry." },
                { "task": "Write one next step for today", "why": "Naming one step creates usable momentum." }
              ],
              "closing": "A clear move matters more than more rumination.",
              "quote": null,
              "mood": "reflective"
            }
            """;
    }

    private static string BuildNoRecommendationsJson(string evidenceAnchor)
    {
        var evidenceJson = JsonSerializer.Serialize(evidenceAnchor);

        return $$"""
            {
              "opening": "Let's examine this carefully.",
              "summary": "The entry contains enough detail for reflection.",
              "insights": [
                { "title": "Pressure is visible", "body": "You name a clear source of strain instead of staying abstract.", "emoji": "🧠", "evidenceFromText": {{evidenceJson}} },
                { "title": "Momentum is possible", "body": "A practical step would reduce uncertainty quickly.", "emoji": "🧭", "evidenceFromText": null }
              ],
              "recommendations": [],
              "closing": "A clear move matters more than more rumination.",
              "quote": null,
              "mood": "reflective"
            }
            """;
    }

    private static string BuildTooManyRecommendationsJson(string evidenceAnchor)
    {
        var evidenceJson = JsonSerializer.Serialize(evidenceAnchor);

        return $$"""
            {
              "opening": "Let's examine this carefully.",
              "summary": "The entry is specific enough to ground action.",
              "insights": [
                { "title": "Pressure is visible", "body": "You name a clear source of strain instead of staying abstract.", "emoji": "🧠", "evidenceFromText": {{evidenceJson}} },
                { "title": "Momentum is possible", "body": "A practical step would reduce uncertainty quickly.", "emoji": "🧭", "evidenceFromText": null }
              ],
              "recommendations": [
                { "task": "Write one next step for today", "why": "Naming one step reduces the pressure in the current entry." },
                { "task": "Schedule ten minutes to start", "why": "A short time block lowers friction." },
                { "task": "Name the main obstacle in one sentence", "why": "This clarifies what needs to change." },
                { "task": "Remove one distraction before you begin", "why": "Less noise makes action easier." },
                { "task": "Send a short update to the affected person", "why": "A small communication step can reduce uncertainty." }
              ],
              "closing": "A clear move matters more than more rumination.",
              "quote": null,
              "mood": "reflective"
            }
            """;
    }

    private static string BuildSingleRecommendationJson(string evidenceAnchor)
    {
        var evidenceJson = JsonSerializer.Serialize(evidenceAnchor);

        return $$"""
            {
              "opening": "Let's examine this carefully.",
              "summary": "The entry contains enough detail for a practical response.",
              "insights": [
                { "title": "Pressure is visible", "body": "You name a clear source of strain instead of staying abstract.", "emoji": "🧠", "evidenceFromText": {{evidenceJson}} },
                { "title": "Momentum is possible", "body": "A practical step would reduce uncertainty quickly.", "emoji": "🧭", "evidenceFromText": null }
              ],
              "recommendations": [
                { "task": "Write one next step for today", "why": "Naming one step reduces the pressure in the current entry." }
              ],
              "closing": "A clear move matters more than more rumination.",
              "quote": null,
              "mood": "reflective"
            }
            """;
    }

    private static string BuildWeakRecommendationTaskJson(string evidenceAnchor)
    {
        var evidenceJson = JsonSerializer.Serialize(evidenceAnchor);

        return $$"""
            {
              "opening": "Let's examine this carefully.",
              "summary": "The entry contains enough detail for a practical response.",
              "insights": [
                { "title": "Pressure is visible", "body": "You name a clear source of strain instead of staying abstract.", "emoji": "🧠", "evidenceFromText": {{evidenceJson}} },
                { "title": "Momentum is possible", "body": "A practical step would reduce uncertainty quickly.", "emoji": "🧭", "evidenceFromText": null }
              ],
              "recommendations": [
                { "task": "Consider writing one next step", "why": "Naming one step reduces the pressure in the current entry." },
                { "task": "Schedule five minutes to begin", "why": "A short time block lowers the friction described in the current entry." }
              ],
              "closing": "A clear move matters more than more rumination.",
              "quote": null,
              "mood": "reflective"
            }
            """;
    }

    private static string BuildStreamSplitWordBoundaryJson(string evidenceAnchor)
    {
        var evidenceJson = JsonSerializer.Serialize(evidenceAnchor);

        return $$"""
            {
              "opening": "Let's examine this carefully.",
              "summary": "The entry is brief, but still specific enough to produce grounded next steps.",
              "insights": [
                { "title": "A direct anchor exists", "body": "Even a short entry can provide usable evidence when the wording stays grounded.", "emoji": "🧠", "evidenceFromText": {{evidenceJson}} },
                { "title": "A routine can start small", "body": "A minimal structure can still turn a short note into a repeatable reflection habit.", "emoji": "🧭", "evidenceFromText": null }
              ],
              "recommendations": [
                { "task": "Begin a 2-minute daily journaling practice starting with a simple 'Hi' line", "why": "A tiny ritual lowers the effort required to start." },
                { "task": "Add one sentence naming what you want to notice today", "why": "A single observation target makes the short entry more useful." }
              ],
              "closing": "A short entry can still become a consistent practice.",
              "quote": null,
              "mood": "reflective"
            }
            """;
    }

    private static (bool ThrowProviderException, string Content, int DelayMs) BuildExtractionResponse(string combinedPrompt)
    {
        OnExtractionPromptBuilt?.Invoke(combinedPrompt);

        var journalItems = GetJournalItemSummaries(combinedPrompt);

        if (combinedPrompt.Contains("[FORCE_PATTERN_PROVIDER_EXCEPTION]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: true, Content: string.Empty, DelayMs: 0);
        }

        if (combinedPrompt.Contains("[FORCE_PROVIDER_EXCEPTION]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: true, Content: string.Empty, DelayMs: 0);
        }

        if (combinedPrompt.Contains("[FORCE_PATTERN_TIMEOUT]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildEmptyPatternCandidatesJson(), DelayMs: 2000);
        }

        if (combinedPrompt.Contains("[FORCE_PATTERN_TOO_MANY]", StringComparison.Ordinal))
        {
            if (journalItems.Count < 2)
            {
                return (false, BuildEmptyPatternCandidatesJson(), 0);
            }

            var candidates = new[]
            {
                CreatePatternCandidateObject("Pressure avoidance loop", journalItems.Take(2).ToList()),
                CreatePatternCandidateObject("Late-night rumination loop", journalItems.Take(2).ToList()),
                CreatePatternCandidateObject("Third unwanted pattern", journalItems.Take(2).ToList())
            };

            return (false, JsonSerializer.Serialize(candidates), 0);
        }

        if (combinedPrompt.Contains("[FORCE_PATTERN_SINGLE_ENTRY]", StringComparison.Ordinal))
        {
            if (journalItems.Count == 0)
            {
                return (false, BuildEmptyPatternCandidatesJson(), 0);
            }

            var candidate = new
            {
                title = "Pressure avoidance loop",
                summary = "A pressure spike leads to hesitation.",
                category = "focus",
                confidenceScore = 84,
                evidence = new[]
                {
                    CreateEvidenceObject(journalItems[0].Id, journalItems[0].Excerpt, "exactExcerpt", 82)
                }
            };

            return (false, JsonSerializer.Serialize(new[] { candidate }), 0);
        }

        if (combinedPrompt.Contains("[FORCE_PATTERN_DUPLICATE_ENTRY]", StringComparison.Ordinal))
        {
            if (journalItems.Count == 0)
            {
                return (false, BuildEmptyPatternCandidatesJson(), 0);
            }

            var candidate = new
            {
                title = "Pressure avoidance loop",
                summary = "The same entry is incorrectly cited twice.",
                category = "focus",
                confidenceScore = 84,
                evidence = new[]
                {
                    CreateEvidenceObject(journalItems[0].Id, journalItems[0].Excerpt, "exactExcerpt", 82),
                    CreateEvidenceObject(journalItems[0].Id, journalItems[0].Excerpt, "exactExcerpt", 79)
                }
            };

            return (false, JsonSerializer.Serialize(new[] { candidate }), 0);
        }

        if (combinedPrompt.Contains("[FORCE_PATTERN_UNKNOWN_ENTRY]", StringComparison.Ordinal))
        {
            if (journalItems.Count == 0)
            {
                return (false, BuildEmptyPatternCandidatesJson(), 0);
            }

            var candidate = new
            {
                title = "Pressure avoidance loop",
                summary = "One citation points to an unknown entry.",
                category = "focus",
                confidenceScore = 84,
                evidence = new[]
                {
                    CreateEvidenceObject(journalItems[0].Id, journalItems[0].Excerpt, "exactExcerpt", 82),
                    CreateEvidenceObject(999999, "Unknown entry excerpt", "closeParaphrase", 77)
                }
            };

            return (false, JsonSerializer.Serialize(new[] { candidate }), 0);
        }

        if (combinedPrompt.Contains("[FORCE_PATTERN_UNANCHORED]", StringComparison.Ordinal))
        {
            if (journalItems.Count < 2)
            {
                return (false, BuildEmptyPatternCandidatesJson(), 0);
            }

            var candidate = new
            {
                title = "Pressure avoidance loop",
                summary = "The evidence is not actually anchored to the source entries.",
                category = "focus",
                confidenceScore = 84,
                evidence = new[]
                {
                    CreateEvidenceObject(journalItems[0].Id, "invented anchor phrase", "closeParaphrase", 82),
                    CreateEvidenceObject(journalItems[1].Id, "another invented anchor phrase", "closeParaphrase", 79)
                }
            };

            return (false, JsonSerializer.Serialize(new[] { candidate }), 0);
        }

        if (combinedPrompt.Contains("[FORCE_PATTERN_GENERIC_OVERLAP]", StringComparison.Ordinal))
        {
            if (journalItems.Count < 2)
            {
                return (false, BuildEmptyPatternCandidatesJson(), 0);
            }

            var candidate = new
            {
                title = "Generic loop",
                summary = "The evidence is anchored, but too abstract to prove a repeated pattern.",
                category = "focus",
                confidenceScore = 72,
                evidence = new[]
                {
                    CreateEvidenceObject(journalItems[0].Id, journalItems[0].Excerpt, "exactExcerpt", 70),
                    CreateEvidenceObject(journalItems[1].Id, journalItems[1].Excerpt, "exactExcerpt", 69)
                }
            };

            return (false, JsonSerializer.Serialize(new[] { candidate }), 0);
        }

        if (combinedPrompt.Contains("[FORCE_PATTERN_TWO_VALID]", StringComparison.Ordinal))
        {
            if (journalItems.Count < 4)
            {
                return (false, BuildEmptyPatternCandidatesJson(), 0);
            }

            var candidates = new[]
            {
                CreatePatternCandidateObject("Pressure avoidance loop", journalItems.Take(2).ToList()),
                CreatePatternCandidateObject("Late-night rumination loop", journalItems.Skip(2).Take(2).ToList())
            };

            return (false, JsonSerializer.Serialize(candidates), 0);
        }

        if (combinedPrompt.Contains("[FORCE_PATTERN_DUPLICATE_KEYS]", StringComparison.Ordinal))
        {
            if (journalItems.Count < 2)
            {
                return (false, BuildEmptyPatternCandidatesJson(), 0);
            }

            var patternJournalItems = journalItems.Take(2).ToList();
            var candidates = new[]
            {
                CreatePatternCandidateObject("Pressure avoidance loop", patternJournalItems),
                CreatePatternCandidateObject("Pressure-avoidance loop!!!", patternJournalItems)
            };

            return (false, JsonSerializer.Serialize(candidates), 0);
        }

        if (combinedPrompt.Contains("[FORCE_PATTERN_VALID]", StringComparison.Ordinal))
        {
            if (journalItems.Count < 2)
            {
                return (false, BuildEmptyPatternCandidatesJson(), 0);
            }

            var candidate = CreatePatternCandidateObject("Pressure avoidance loop", journalItems.Take(2).ToList());
            return (false, JsonSerializer.Serialize(new[] { candidate }), 0);
        }

        return (false, BuildEmptyPatternCandidatesJson(), 0);
    }

    private static string DeriveParaphraseEvidence(string evidenceAnchor)
    {
        var normalized = evidenceAnchor
            .ReplaceLineEndings(" ")
            .Trim();

        if (string.IsNullOrWhiteSpace(normalized))
        {
            return "No anchored evidence available from the entry content.";
        }

        var tokens = Regex
            .Split(normalized, @"\s+")
            .Select(token => token.Trim(' ', ',', '.', '!', '?', ';', ':', '"', '\'', '(', ')'))
            .Where(token => token.Length >= 3)
            .Take(5)
            .ToArray();

        if (tokens.Length < 4)
        {
            return $"{normalized} anchor";
        }

        return $"{string.Join(" ", tokens)} anchor";
    }

    private static string DeriveEvidenceAnchor(string combinedPrompt)
    {
        const string contentMarker = "Current Journal Item Content:";
        const string divider = "---";

        var markerIndex = combinedPrompt.IndexOf(contentMarker, StringComparison.Ordinal);
        if (markerIndex < 0)
        {
            return "No journal item excerpt available for this generated response.";
        }

        var afterMarker = combinedPrompt[(markerIndex + contentMarker.Length)..];
        var firstDividerIndex = afterMarker.IndexOf(divider, StringComparison.Ordinal);
        if (firstDividerIndex < 0)
        {
            return "No journal item excerpt available for this generated response.";
        }

        var afterFirstDivider = afterMarker[(firstDividerIndex + divider.Length)..];
        var secondDividerIndex = afterFirstDivider.IndexOf(divider, StringComparison.Ordinal);
        if (secondDividerIndex < 0)
        {
            return "No journal item excerpt available for this generated response.";
        }

        var content = afterFirstDivider[..secondDividerIndex].Trim();
        content = Regex.Replace(content, @"\[(FORCE_[A-Z0-9_]+)\]", string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(content))
        {
            return "No journal item excerpt available for this generated response.";
        }

        var normalized = content.ReplaceLineEndings(" ").Trim();
        return normalized.Length <= 160
            ? normalized
            : $"{normalized[..160].TrimEnd()}...";
    }

    private static List<(int Id, int JournalId, string Excerpt)> GetJournalItemSummaries(string combinedPrompt)
    {
        var journalItems = new List<(int Id, int JournalId, string Excerpt)>();
        int? currentJournalItemId = null;
        var currentJournalId = 0;
        var waitingForContentBlock = false;
        var capturingContent = false;
        var contentLines = new List<string>();

        foreach (var rawLine in combinedPrompt.Split('\n'))
        {
            var line = rawLine.Trim();

            if (line.StartsWith("- Journal Item Id:", StringComparison.Ordinal))
            {
                var value = line["- Journal Item Id:".Length..].Trim();
                currentJournalItemId = int.TryParse(value, out var parsedId) ? parsedId : null;
                currentJournalId = 0;
                waitingForContentBlock = false;
                capturingContent = false;
                contentLines.Clear();
                continue;
            }

            if (line.StartsWith("Current Journal Item Id:", StringComparison.Ordinal))
            {
                var value = line["Current Journal Item Id:".Length..].Trim();
                currentJournalItemId = int.TryParse(value, out var parsedId) ? parsedId : null;
                currentJournalId = 0;
                waitingForContentBlock = false;
                capturingContent = false;
                contentLines.Clear();
                continue;
            }

            if (currentJournalItemId.HasValue &&
                (line.StartsWith("Journal Id:", StringComparison.Ordinal) || line.StartsWith("Current Journal Id:", StringComparison.Ordinal)))
            {
                var prefix = line.StartsWith("Current Journal Id:", StringComparison.Ordinal)
                    ? "Current Journal Id:"
                    : "Journal Id:";
                var value = line[prefix.Length..].Trim();
                currentJournalId = int.TryParse(value, out var parsedId) ? parsedId : 0;
                continue;
            }

            if (currentJournalItemId.HasValue &&
                (line.StartsWith("Content:", StringComparison.Ordinal) || line.StartsWith("Current Journal Item Content:", StringComparison.Ordinal)))
            {
                waitingForContentBlock = true;
                contentLines.Clear();
                continue;
            }

            if (currentJournalItemId.HasValue && waitingForContentBlock && string.Equals(line, "---", StringComparison.Ordinal))
            {
                waitingForContentBlock = false;
                capturingContent = true;
                continue;
            }

            if (currentJournalItemId.HasValue && capturingContent && string.Equals(line, "---", StringComparison.Ordinal))
            {
                var excerpt = string.Join(' ', contentLines).Trim();
                journalItems.Add((currentJournalItemId.Value, currentJournalId, excerpt));
                capturingContent = false;
                contentLines.Clear();
                continue;
            }

            if (currentJournalItemId.HasValue && capturingContent)
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    contentLines.Add(line);
                }
            }
        }

        return journalItems
            .GroupBy(x => x.Id)
            .Select(x => x.First())
            .ToList();
    }

    private static string BuildEmptyPatternCandidatesJson()
    {
        return JsonSerializer.Serialize(Array.Empty<object>());
    }

    private static object CreatePatternCandidateObject(
        string title,
        IReadOnlyList<(int Id, int JournalId, string Excerpt)> journalItems)
    {
        return new
        {
            title,
            summary = "This repeated pattern shows up across multiple recent journal items.",
            category = "focus",
            confidenceScore = 84,
            evidence = journalItems
                .Take(3)
                .Select((journalItem, index) => CreateEvidenceObject(
                    journalItem.Id,
                    journalItem.Excerpt,
                    index == 0 ? "exactExcerpt" : "closeParaphrase",
                    84 - (index * 4)))
                .ToArray()
        };
    }

    private static object CreateEvidenceObject(
        int journalItemId,
        string excerpt,
        string signalType,
        int strength)
    {
        return new
        {
            journalItemId,
            excerpt = ClipExcerpt(excerpt),
            signalType,
            strength
        };
    }

    private static string ClipExcerpt(string excerpt)
    {
        var trimmed = excerpt.Trim();
        if (trimmed.Length <= 140)
        {
            return trimmed;
        }

        return $"{trimmed[..140].TrimEnd()}...";
    }
}
