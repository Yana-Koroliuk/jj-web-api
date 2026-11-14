using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.Overview;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Overview.GetJournalItemCounts;

public record GetOverviewJournalItemCountsQuery(string? Period, string? Timezone) : IQuery<OverviewJournalItemCountsDto>;

public sealed class GetOverviewJournalItemCountsQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    TimeProvider timeProvider) : IQueryHandler<GetOverviewJournalItemCountsQuery, OverviewJournalItemCountsDto>
{
    public async Task<OverviewJournalItemCountsDto> Handle(GetOverviewJournalItemCountsQuery request, CancellationToken cancellationToken)
    {
        var timeZone = OverviewTimeZoneResolver.ResolveOrUtc(request.Timezone);
        var dateContext = new OverviewDateContext(timeZone, timeProvider.GetUtcNow());
        var selection = OverviewPeriodParser.ParseOrDefault(request.Period, dateContext);
        var periodContext = OverviewPeriodParser.GetPeriodContext(selection, dateContext);

        var bucketKeys = periodContext.Buckets.Select(x => x.Key).ToHashSet(StringComparer.Ordinal);

        var journalItems = await context.JournalItems
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .Where(x => x.CreatedOn >= periodContext.UtcRangeStart && x.CreatedOn < periodContext.UtcRangeEndExclusive)
            .Select(x => new { x.JournalId, x.CreatedOn })
            .ToListAsync(cancellationToken);

        var bucketTotalsByJournal = new Dictionary<string, Dictionary<int, int>>(StringComparer.Ordinal);

        foreach (var item in journalItems)
        {
            var bucketKey = periodContext.GetBucketKey(item.CreatedOn);
            if (!bucketKeys.Contains(bucketKey))
            {
                continue;
            }

            if (!bucketTotalsByJournal.TryGetValue(bucketKey, out var journalTotals))
            {
                journalTotals = new Dictionary<int, int>();
                bucketTotalsByJournal[bucketKey] = journalTotals;
            }

            journalTotals[item.JournalId] = journalTotals.GetValueOrDefault(item.JournalId) + 1;
        }

        var chartData = new List<JournalItemCountsBucketDto>(periodContext.Buckets.Count);

        foreach (var bucket in periodContext.Buckets)
        {
            var totals = bucketTotalsByJournal.GetValueOrDefault(bucket.Key) ?? new Dictionary<int, int>();
            var values = totals
                .Select(x => new JournalItemCountsBucketValueDto(x.Key, x.Value))
                .ToList();

            var total = 0;

            foreach (var (journalId, count) in totals)
            {
                total += count;
            }

            chartData.Add(new JournalItemCountsBucketDto
            {
                BucketKey = bucket.Key,
                BucketDate = bucket.Date,
                Total = total,
                Values = values
            });
        }

        return new OverviewJournalItemCountsDto(chartData);
    }
}
