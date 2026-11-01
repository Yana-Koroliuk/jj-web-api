using JAM.Application.Abstractions.Data;
using JAM.Application.DTOs;
using JAM.Domain.JournalItems;
using JAM.Domain.UserPatterns;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiAnalyses.Create.Analyses;

internal sealed class AiAnalysisContextProvider(IApplicationDbContext context)
{
    private const int RecentJournalItemsLimit = 3;
    private const int RelevantUserPatternsLimit = 3;

    public async Task<IReadOnlyList<JournalItem>> GetRecentJournalItemsAsync(JournalItem journalItem, CancellationToken cancellationToken)
    {
        return await context.JournalItems
            .AsNoTracking()
            .Where(x => x.UserId == journalItem.UserId && x.JournalId == journalItem.JournalId && x.Id != journalItem.Id)
            .OrderByDescending(x => x.CreatedOn)
            .Take(RecentJournalItemsLimit)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UserPatternDto>> GetRelevantUserPatternsAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await context.UserPatterns
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.Status == UserPatternStatus.Active)
            .OrderByDescending(x => x.LastSeenOn)
            .ThenByDescending(x => x.ConfidenceScore)
            .ThenByDescending(x => x.EvidenceCount)
            .ThenByDescending(x => x.Id)
            .Select(x => new UserPatternDto(
                x.Id,
                x.Title,
                x.Summary,
                x.Category,
                x.Status,
                x.ConfidenceScore,
                x.EvidenceCount,
                x.LastSeenOn))
            .Take(RelevantUserPatternsLimit)
            .ToListAsync(cancellationToken);
    }
}
