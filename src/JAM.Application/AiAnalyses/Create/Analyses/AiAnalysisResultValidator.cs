using JAM.Application.DTOs;
using System.Text.RegularExpressions;

namespace JAM.Application.AiAnalyses.Create.Analyses;

internal interface IAiAnalysisResultValidator
{
    bool TryValidate(string rawResponse, string journalItemContent, out AiAnalysisResultDto result, out string failureReason);
}

internal sealed class AiAnalysisResultValidator(IAiAnalysisResultJsonSerializer resultJsonSerializer) : IAiAnalysisResultValidator
{
    private const int MinResultItemCount = 1;
    private const int MaxResultItemCount = 4;
    private const int DefaultConcreteTokenLength = 3;
    private static readonly Regex ForceMarkerRegex = new(@"\[FORCE_[A-Z0-9_]+\]", RegexOptions.Compiled);
    private static readonly Regex TokenSplitRegex = new(@"[^\p{L}\p{N}]+", RegexOptions.Compiled);
    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

    public bool TryValidate(string rawResponse, string journalItemContent, out AiAnalysisResultDto result, out string failureReason)
    {
        result = default!;
        failureReason = string.Empty;

        if (string.IsNullOrWhiteSpace(rawResponse))
        {
            failureReason = "empty_response";
            return false;
        }

        if (!resultJsonSerializer.TryDeserialize(rawResponse, out var deserialized) || deserialized is null)
        {
            failureReason = "parse_failed";
            return false;
        }

        if (string.IsNullOrWhiteSpace(deserialized.Opening))
        {
            failureReason = "validation_failed:missing_opening";
            return false;
        }

        if (string.IsNullOrWhiteSpace(deserialized.Summary))
        {
            failureReason = "validation_failed:missing_summary";
            return false;
        }

        if (string.IsNullOrWhiteSpace(deserialized.Closing))
        {
            failureReason = "validation_failed:missing_closing";
            return false;
        }

        if (deserialized.Insights is not { Count: >= MinResultItemCount and <= MaxResultItemCount })
        {
            failureReason = "validation_failed:insights_count_invalid";
            return false;
        }

        if (deserialized.Insights.Any(x => string.IsNullOrWhiteSpace(x.Title) || string.IsNullOrWhiteSpace(x.Body)))
        {
            failureReason = "validation_failed:insight_item_incomplete";
            return false;
        }

        var distinctInsights = deserialized.Insights
            .Select(x => NormalizeComparableText($"{x.Title} {x.Body}"))
            .ToHashSet(StringComparer.Ordinal);

        if (distinctInsights.Count != deserialized.Insights.Count)
        {
            failureReason = "validation_failed:insights_not_distinct";
            return false;
        }

        if (!deserialized.Insights.Any(x => !string.IsNullOrWhiteSpace(x.EvidenceFromText)))
        {
            failureReason = "validation_failed:evidence_missing";
            return false;
        }

        if (deserialized.Recommendations is not { Count: >= MinResultItemCount and <= MaxResultItemCount })
        {
            failureReason = "validation_failed:recommendations_count_invalid";
            return false;
        }

        if (deserialized.Recommendations.Any(x => string.IsNullOrWhiteSpace(x.Task) || string.IsNullOrWhiteSpace(x.Why)))
        {
            failureReason = "validation_failed:recommendation_item_incomplete";
            return false;
        }

        var distinctRecommendationTasks = deserialized.Recommendations
            .Select(x => NormalizeComparableText(x.Task))
            .ToHashSet(StringComparer.Ordinal);

        if (distinctRecommendationTasks.Count != deserialized.Recommendations.Count)
        {
            failureReason = "validation_failed:recommendation_tasks_not_distinct";
            return false;
        }

        if (!Enum.IsDefined(deserialized.Mood))
        {
            failureReason = "validation_failed:invalid_mood";
            return false;
        }

        if (!HasAnchoredEvidence(deserialized.Insights.Select(x => x.EvidenceFromText), journalItemContent))
        {
            failureReason = "validation_failed:evidence_not_anchored";
            return false;
        }

        result = deserialized;
        return true;
    }

    private static bool HasAnchoredEvidence(IEnumerable<string?> evidenceValues, string sourceText)
    {
        return evidenceValues.Any(evidence => IsAnchoredEvidence(evidence, sourceText));
    }

    private static bool IsAnchoredEvidence(string? evidence, string sourceText, int minConcreteTokenOverlap = 3, int minConcreteTokenLength = DefaultConcreteTokenLength)
    {
        if (string.IsNullOrWhiteSpace(evidence))
        {
            return false;
        }

        var sanitizedSource = ForceMarkerRegex.Replace(sourceText, string.Empty);
        var normalizedSource = WhitespaceRegex.Replace(sanitizedSource.ReplaceLineEndings(" "), " ").Trim();
        if (string.IsNullOrWhiteSpace(normalizedSource))
        {
            return false;
        }

        var normalizedEvidence = WhitespaceRegex.Replace(evidence.ReplaceLineEndings(" "), " ").Trim();
        if (string.IsNullOrWhiteSpace(normalizedEvidence))
        {
            return false;
        }

        if (normalizedSource.Contains(normalizedEvidence, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var sourceTokens = ExtractConcreteTokens(normalizedSource, minConcreteTokenLength);
        if (sourceTokens.Count == 0)
        {
            return false;
        }

        var evidenceTokens = ExtractConcreteTokens(normalizedEvidence, minConcreteTokenLength);
        var requiredConcreteTokenOverlap = Math.Min(minConcreteTokenOverlap, sourceTokens.Count);

        return evidenceTokens.Count(token => sourceTokens.Contains(token)) >= requiredConcreteTokenOverlap;
    }

    private static string NormalizeComparableText(string value)
    {
        return WhitespaceRegex.Replace(value.ReplaceLineEndings(" "), " ").Trim().ToLowerInvariant();
    }

    private static HashSet<string> ExtractConcreteTokens(string value, int minConcreteTokenLength = DefaultConcreteTokenLength)
    {
        var tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var token in TokenSplitRegex.Split(value))
        {
            if (token.Length >= minConcreteTokenLength)
            {
                tokens.Add(token);
            }
        }

        return tokens;
    }
}
