using Microsoft.Extensions.AI;
using System.Text.Json;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace JAM.IntegrationTests.Abstractions;

internal sealed class FakeChatClient : IChatClient
{
    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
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

        yield return new ChatResponseUpdate(ChatRole.Assistant, response.Content);
        await Task.CompletedTask;
    }

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var response = BuildResponse(messages);

        if (response.ThrowProviderException)
        {
            throw new InvalidOperationException("Fake provider exception");
        }

        var chatResponse = new ChatResponse(
            new ChatMessage(ChatRole.Assistant, response.Content));

        return Task.FromResult(chatResponse);
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }

    private static (bool ThrowProviderException, string Content, int DelayMs) BuildResponse(IEnumerable<ChatMessage> messages)
    {
        var combined = string.Join('\n', messages.Select(x => x.Text));
        var isRepair = combined.Contains("failed JSON parsing", StringComparison.OrdinalIgnoreCase);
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

        if (combined.Contains("[FORCE_MULTILINGUAL_EVIDENCE]", StringComparison.Ordinal))
        {
            return (ThrowProviderException: false, Content: BuildMultilingualValidJson(evidenceAnchor), DelayMs: 0);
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
                { "title": "Define one next action", "body": "Write one concrete step you can complete today in under ten minutes." }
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
                { "title": "Ship one meaningful step", "body": "Pick one action that materially moves your priority forward today." }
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
                { "title": "Pick one step", "body": "Choose one action you can complete in under ten minutes." }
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
                { "title": "Pick one step", "body": "Choose one action you can complete in under ten minutes." }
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
                { "title": "Define one immediate step", "body": "Write and complete one concrete action in the next ten minutes." }
              ],
              "closing": "Clarity grows when action follows reflection.",
              "quote": "Small committed steps beat perfect plans.",
              "mood": "reflective"
            }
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
                { "title": "Take one micro-step", "body": "Choose one five-minute action connected directly to the anchored phrase." }
              ],
              "closing": "Grounded reflection plus one small action is enough for now.",
              "quote": null,
              "mood": "reflective"
            }
            """;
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
        const string contentMarker = "Current Entry Content:";
        const string divider = "---";

        var markerIndex = combinedPrompt.IndexOf(contentMarker, StringComparison.Ordinal);
        if (markerIndex < 0)
        {
            return "No entry excerpt available for this generated response.";
        }

        var afterMarker = combinedPrompt[(markerIndex + contentMarker.Length)..];
        var firstDividerIndex = afterMarker.IndexOf(divider, StringComparison.Ordinal);
        if (firstDividerIndex < 0)
        {
            return "No entry excerpt available for this generated response.";
        }

        var afterFirstDivider = afterMarker[(firstDividerIndex + divider.Length)..];
        var secondDividerIndex = afterFirstDivider.IndexOf(divider, StringComparison.Ordinal);
        if (secondDividerIndex < 0)
        {
            return "No entry excerpt available for this generated response.";
        }

        var content = afterFirstDivider[..secondDividerIndex].Trim();
        content = Regex.Replace(content, @"\[(FORCE_[A-Z0-9_]+)\]", string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(content))
        {
            return "No entry excerpt available for this generated response.";
        }

        var normalized = content.ReplaceLineEndings(" ").Trim();
        return normalized.Length <= 160
            ? normalized
            : $"{normalized[..160].TrimEnd()}...";
    }
}
