using JAM.Application.Abstractions.Data;
using JAM.Domain.JournalItems;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.UserPatterns.Create.Patterns;

internal sealed class UserPatternContextProvider(IApplicationDbContext context)
{
    private const int RecentJournalItemsLimit = 7;

    public async Task<IReadOnlyList<JournalItem>> GetRecentJournalItemsAsync(JournalItem journalItem, CancellationToken cancellationToken)
    {
        var recentJournalItems = await context.JournalItems
            .AsNoTracking()
            .Where(x =>
                x.UserId == journalItem.UserId &&
                x.JournalId == journalItem.JournalId &&
                x.Id != journalItem.Id &&
                !string.IsNullOrWhiteSpace(x.ContentPlain))
            .OrderByDescending(x => x.CreatedOn)
            .Take(RecentJournalItemsLimit)
            .ToListAsync(cancellationToken);

        return recentJournalItems;
    }
}
