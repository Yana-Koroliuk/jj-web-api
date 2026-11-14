using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.Overview;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Overview.GetMoodTrends;

public record GetOverviewMoodTrendsQuery(string? Period, string? Timezone) : IQuery<OverviewMoodTrendsDto>;

public sealed class GetOverviewMoodTrendsQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    TimeProvider timeProvider) : IQueryHandler<GetOverviewMoodTrendsQuery, OverviewMoodTrendsDto>
{
    public async Task<OverviewMoodTrendsDto> Handle(GetOverviewMoodTrendsQuery request, CancellationToken cancellationToken)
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
            .Where(x => x.Mood != null && x.Mood >= 0 && x.Mood <= 5)
            .Select(x => new { x.Mood, x.CreatedOn })
            .ToListAsync(cancellationToken);

        var aggregates = new Dictionary<string, MoodAggregate>(StringComparer.Ordinal);
        var periodMoodTotal = 0;
        var periodRatedJournalItems = 0;

        foreach (var item in journalItems)
        {
            var bucketKey = periodContext.GetBucketKey(item.CreatedOn);
            if (!bucketKeys.Contains(bucketKey))
            {
                continue;
            }

            if (!aggregates.TryGetValue(bucketKey, out var aggregate))
            {
                aggregate = new MoodAggregate();
                aggregates[bucketKey] = aggregate;
            }

            aggregate.TotalMood += item.Mood!.Value;
            aggregate.RatedJournalItems += 1;

            periodMoodTotal += item.Mood.Value;
            periodRatedJournalItems += 1;
        }

        var chartData = periodContext.Buckets
            .Select(bucket =>
            {
                var aggregate = aggregates.GetValueOrDefault(bucket.Key);
                double? averageMood = aggregate is null || aggregate.RatedJournalItems == 0
                    ? null
                    : aggregate.TotalMood / (double)aggregate.RatedJournalItems;

                return new MoodTrendBucketDto(
                    bucket.Key,
                    bucket.Date,
                    averageMood,
                    aggregate?.RatedJournalItems ?? 0);
            })
            .ToList();

        double? overallAverage = periodRatedJournalItems > 0
            ? periodMoodTotal / (double)periodRatedJournalItems
            : null;

        return new OverviewMoodTrendsDto(chartData, overallAverage, periodRatedJournalItems);
    }

    private sealed class MoodAggregate
    {
        public int TotalMood { get; set; }
        public int RatedJournalItems { get; set; }
    }
}
