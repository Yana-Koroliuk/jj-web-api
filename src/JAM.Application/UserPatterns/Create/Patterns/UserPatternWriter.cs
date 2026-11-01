using JAM.Application.Abstractions.Data;
using JAM.Domain.UserPatterns;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.UserPatterns.Create.Patterns;

internal sealed class UserPatternWriter(IApplicationDbContext context)
{
    public async Task<int> CreateAsync(Guid userId, IReadOnlyCollection<UserPatternCandidate> candidates, CancellationToken cancellationToken)
    {
        context.UserPatternQuotaUsages.Add(new UserPatternQuotaUsage
        {
            UserId = userId
        });

        if (candidates.Count == 0)
        {
            await context.SaveChangesAsync(cancellationToken);
            return 0;
        }

        var candidateKeys = candidates
            .Select(x => UserPatternTextNormalizer.BuildPatternKey(x.Title))
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (candidateKeys.Count == 0)
        {
            await context.SaveChangesAsync(cancellationToken);
            return 0;
        }

        var existingPatterns = await context.UserPatterns
            .Include(x => x.Evidence)
            .Where(x =>
                x.UserId == userId &&
                candidateKeys.Contains(x.PatternKey) &&
                x.Status != UserPatternStatus.Archived)
            .ToListAsync(cancellationToken);

        var patternsByKey = existingPatterns.ToDictionary(x => x.PatternKey, StringComparer.Ordinal);
        var persistedKeys = new HashSet<string>(StringComparer.Ordinal);
        var now = DateTimeOffset.UtcNow;

        foreach (var candidate in candidates)
        {
            var patternKey = UserPatternTextNormalizer.BuildPatternKey(candidate.Title);
            if (string.IsNullOrWhiteSpace(patternKey))
            {
                continue;
            }

            persistedKeys.Add(patternKey);

            if (!patternsByKey.TryGetValue(patternKey, out var pattern))
            {
                pattern = new UserPattern
                {
                    UserId = userId,
                    PatternKey = patternKey,
                    FirstSeenOn = now
                };

                patternsByKey[patternKey] = pattern;
                context.UserPatterns.Add(pattern);
            }

            pattern.Title = UserPatternTextNormalizer.Truncate(candidate.Title, UserPatternTextNormalizer.TitleMaxLength);
            pattern.Summary = UserPatternTextNormalizer.Truncate(candidate.Summary, UserPatternTextNormalizer.SummaryMaxLength);
            pattern.Status = UserPatternStatus.Active;
            pattern.ConfidenceScore = candidate.ConfidenceScore;
            pattern.LastSeenOn = now;

            var sanitizedCategory = UserPatternTextNormalizer.TruncateNullable(candidate.Category, UserPatternTextNormalizer.CategoryMaxLength);
            if (!string.IsNullOrWhiteSpace(sanitizedCategory))
            {
                pattern.Category = sanitizedCategory;
            }

            var evidenceByJournalItemId = pattern.Evidence
                .Where(x => x.JournalItemId.HasValue)
                .ToDictionary(x => x.JournalItemId!.Value, x => x);

            foreach (var evidence in candidate.Evidence)
            {
                if (!evidenceByJournalItemId.TryGetValue(evidence.JournalItemId, out var existingEvidence))
                {
                    pattern.Evidence.Add(new UserPatternEvidence
                    {
                        JournalItemId = evidence.JournalItemId,
                        Excerpt = UserPatternTextNormalizer.Truncate(evidence.Excerpt, UserPatternTextNormalizer.ExcerptMaxLength),
                        SignalType = evidence.SignalType,
                        Strength = evidence.Strength
                    });
                    continue;
                }

                if (evidence.Strength < existingEvidence.Strength)
                {
                    continue;
                }

                existingEvidence.Excerpt = UserPatternTextNormalizer.Truncate(evidence.Excerpt, UserPatternTextNormalizer.ExcerptMaxLength);
                existingEvidence.SignalType = evidence.SignalType;
                existingEvidence.Strength = evidence.Strength;
            }

            pattern.EvidenceCount = pattern.Evidence.Count;
        }
        
        await context.SaveChangesAsync(cancellationToken);

        return persistedKeys.Count;
    }
}
