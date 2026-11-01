using JAM.Domain.JournalItems;
using JAM.Domain.UserPatterns;
using System.Text.RegularExpressions;

namespace JAM.Application.UserPatterns.Create.Patterns;

internal interface IUserPatternCandidateValidator
{
    bool TryValidate(
        UserPatternCandidate candidate,
        IReadOnlyDictionary<int, JournalItem> journalItemsById,
        out UserPatternCandidate sanitizedCandidate,
        out string rejectionCode);
}

internal sealed class UserPatternCandidateValidator : IUserPatternCandidateValidator
{
    private const int DefaultConcreteTokenLength = 3;
    private static readonly Regex TokenSplitRegex = new(@"[^\p{L}\p{N}]+", RegexOptions.Compiled);
    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

    public bool TryValidate(
        UserPatternCandidate candidate,
        IReadOnlyDictionary<int, JournalItem> journalItemsById,
        out UserPatternCandidate sanitizedCandidate,
        out string rejectionCode)
    {
        sanitizedCandidate = default!;
        rejectionCode = string.Empty;

        var sanitizedTitle = UserPatternTextNormalizer.Truncate(candidate.Title, UserPatternTextNormalizer.TitleMaxLength);
        var sanitizedSummary = UserPatternTextNormalizer.Truncate(candidate.Summary, UserPatternTextNormalizer.SummaryMaxLength);
        var sanitizedCategory = UserPatternTextNormalizer.TruncateNullable(candidate.Category, UserPatternTextNormalizer.CategoryMaxLength);

        if (string.IsNullOrWhiteSpace(sanitizedTitle) || string.IsNullOrWhiteSpace(sanitizedSummary))
        {
            rejectionCode = "pattern_missing_title_or_summary";
            return false;
        }

        if (candidate.ConfidenceScore is < 0 or > 100)
        {
            rejectionCode = "pattern_invalid_confidence";
            return false;
        }

        if (candidate.Evidence is not { Count: >= 2 and <= 3 })
        {
            rejectionCode = "pattern_invalid_evidence_count";
            return false;
        }

        var distinctJournalItemIds = candidate.Evidence
            .Select(x => x.JournalItemId)
            .Distinct()
            .ToList();

        if (distinctJournalItemIds.Count != candidate.Evidence.Count)
        {
            rejectionCode = "pattern_duplicate_evidence_entries";
            return false;
        }

        var sanitizedEvidence = new List<UserPatternCandidateEvidence>(candidate.Evidence.Count);

        foreach (var evidence in candidate.Evidence)
        {
            if (evidence.SignalType is not UserPatternSignalType.ExactExcerpt and not UserPatternSignalType.CloseParaphrase)
            {
                rejectionCode = "pattern_invalid_signal_type";
                return false;
            }

            if (evidence.Strength is < 0 or > 100)
            {
                rejectionCode = "pattern_invalid_evidence_strength";
                return false;
            }

            if (!journalItemsById.TryGetValue(evidence.JournalItemId, out var sourceJournalItem))
            {
                rejectionCode = "pattern_unknown_journal_item";
                return false;
            }

            var sanitizedExcerpt = UserPatternTextNormalizer.Truncate(evidence.Excerpt, UserPatternTextNormalizer.ExcerptMaxLength);
            if (string.IsNullOrWhiteSpace(sanitizedExcerpt))
            {
                rejectionCode = "pattern_empty_evidence_excerpt";
                return false;
            }

            if (!IsAnchoredEvidence(sanitizedExcerpt, sourceJournalItem.ContentPlain))
            {
                rejectionCode = "pattern_unanchored_evidence";
                return false;
            }

            sanitizedEvidence.Add(new UserPatternCandidateEvidence(
                evidence.JournalItemId,
                sanitizedExcerpt,
                evidence.SignalType,
                evidence.Strength));
        }

        if (!HasCrossJournalItemTokenOverlap(sanitizedEvidence))
        {
            rejectionCode = "pattern_generic_overlap_failed";
            return false;
        }

        sanitizedCandidate = new UserPatternCandidate(
            sanitizedTitle,
            sanitizedSummary,
            sanitizedCategory,
            candidate.ConfidenceScore,
            sanitizedEvidence);

        return true;
    }

    private static bool HasCrossJournalItemTokenOverlap(IReadOnlyList<UserPatternCandidateEvidence> evidence)
    {
        for (var i = 0; i < evidence.Count; i++)
        {
            for (var j = i + 1; j < evidence.Count; j++)
            {
                if (HasSharedConcreteTokenOverlap(evidence[i].Excerpt, evidence[j].Excerpt))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsAnchoredEvidence(string? evidence, string sourceText, int minConcreteTokenOverlap = 3, int minConcreteTokenLength = DefaultConcreteTokenLength)
    {
        if (string.IsNullOrWhiteSpace(evidence))
        {
            return false;
        }

        var normalizedSource = WhitespaceRegex.Replace(sourceText.ReplaceLineEndings(" "), " ").Trim();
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
        return evidenceTokens.Count(token => sourceTokens.Contains(token)) >= minConcreteTokenOverlap;
    }

    private static bool HasSharedConcreteTokenOverlap(string left, string right, int minConcreteTokenOverlap = 2, int minConcreteTokenLength = 4)
    {
        var leftTokens = ExtractConcreteTokens(WhitespaceRegex.Replace(left.ReplaceLineEndings(" "), " ").Trim(), minConcreteTokenLength);
        if (leftTokens.Count == 0)
        {
            return false;
        }

        var rightTokens = ExtractConcreteTokens(WhitespaceRegex.Replace(right.ReplaceLineEndings(" "), " ").Trim(), minConcreteTokenLength);
        if (rightTokens.Count == 0)
        {
            return false;
        }

        return rightTokens.Count(token => leftTokens.Contains(token)) >= minConcreteTokenOverlap;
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
