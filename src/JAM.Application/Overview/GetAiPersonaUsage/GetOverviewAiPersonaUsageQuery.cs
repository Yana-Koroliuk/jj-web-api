using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.Overview;
using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Overview.GetAiPersonaUsage;

public record GetOverviewAiPersonaUsageQuery(string? Period, string? Timezone) : IQuery<OverviewAiPersonaUsageDto>;

public sealed class GetOverviewAiPersonaUsageQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    TimeProvider timeProvider) : IQueryHandler<GetOverviewAiPersonaUsageQuery, OverviewAiPersonaUsageDto>
{
    public async Task<OverviewAiPersonaUsageDto> Handle(GetOverviewAiPersonaUsageQuery request, CancellationToken cancellationToken)
    {
        var timeZone = OverviewTimeZoneResolver.ResolveOrUtc(request.Timezone);
        var dateContext = new OverviewDateContext(timeZone, timeProvider.GetUtcNow());
        var selection = OverviewPeriodParser.ParseOrDefault(request.Period, dateContext);
        var periodContext = OverviewPeriodParser.GetPeriodContext(selection, dateContext);

        var bucketKeys = periodContext.Buckets.Select(x => x.Key).ToHashSet(StringComparer.Ordinal);

        var personas = await context.AiPersonas
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId
                && x.Visibility == AiPersonaVisibility.Private
                && x.Status == EntityStatus.Active)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var activePersonaIds = personas.ToHashSet();

        var analyses = await context.AiAnalyses
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .Where(x => x.CreatedOn >= periodContext.UtcRangeStart && x.CreatedOn < periodContext.UtcRangeEndExclusive)
            .Select(x => new { x.AiPersonaId, x.CreatedOn })
            .ToListAsync(cancellationToken);

        var bucketTotalsByPersona = new Dictionary<string, Dictionary<int, int>>(StringComparer.Ordinal);

        foreach (var analysis in analyses)
        {
            if (!activePersonaIds.Contains(analysis.AiPersonaId))
            {
                continue;
            }

            var bucketKey = periodContext.GetBucketKey(analysis.CreatedOn);
            if (!bucketKeys.Contains(bucketKey))
            {
                continue;
            }

            if (!bucketTotalsByPersona.TryGetValue(bucketKey, out var personaTotals))
            {
                personaTotals = new Dictionary<int, int>();
                bucketTotalsByPersona[bucketKey] = personaTotals;
            }

            personaTotals[analysis.AiPersonaId] = personaTotals.GetValueOrDefault(analysis.AiPersonaId) + 1;
        }

        var chartData = new List<AiPersonaUsageBucketDto>(periodContext.Buckets.Count);

        foreach (var bucket in periodContext.Buckets)
        {
            var totals = bucketTotalsByPersona.GetValueOrDefault(bucket.Key) ?? new Dictionary<int, int>();
            var values = totals
                .Select(x => new AiPersonaUsageBucketValueDto(x.Key, x.Value))
                .ToList();

            var total = 0;

            foreach (var (personaId, count) in totals)
            {
                total += count;
            }

            chartData.Add(new AiPersonaUsageBucketDto
            {
                BucketKey = bucket.Key,
                BucketDate = bucket.Date,
                Total = total,
                Values = values
            });
        }

        return new OverviewAiPersonaUsageDto(chartData);
    }
}
