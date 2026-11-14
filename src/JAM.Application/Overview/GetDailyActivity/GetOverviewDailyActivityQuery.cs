using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.Overview;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Overview.GetDailyActivity;

public record GetOverviewDailyActivityQuery(string? Timezone) : IQuery<OverviewDailyActivityDto>;

public sealed class GetOverviewDailyActivityQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    TimeProvider timeProvider) : IQueryHandler<GetOverviewDailyActivityQuery, OverviewDailyActivityDto>
{
    private const int StreakBatchDays = 32;

    public async Task<OverviewDailyActivityDto> Handle(GetOverviewDailyActivityQuery request, CancellationToken cancellationToken)
    {
        var timeZone = OverviewTimeZoneResolver.ResolveOrUtc(request.Timezone);
        var dateContext = new OverviewDateContext(timeZone, timeProvider.GetUtcNow());

        var weekStart = dateContext.Today.AddDays(-6);
        var utcWeekStart = dateContext.ToUtcStart(weekStart);
        var utcTomorrowStart = dateContext.ToUtcStart(dateContext.Today.AddDays(1));

        var recentCreatedOn = await context.JournalItems
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .Where(x => x.CreatedOn >= utcWeekStart && x.CreatedOn < utcTomorrowStart)
            .Select(x => x.CreatedOn)
            .ToListAsync(cancellationToken);

        var dailyCountMap = recentCreatedOn
            .GroupBy(dateContext.ToLocalDate)
            .ToDictionary(group => group.Key, group => group.Count());

        var weeklyActivity = new List<WeeklyActivityDayDto>(7);
        for (var offset = 6; offset >= 0; offset--)
        {
            var day = dateContext.Today.AddDays(-offset);
            weeklyActivity.Add(new WeeklyActivityDayDto(day, dailyCountMap.GetValueOrDefault(day)));
        }

        var streakDays = await CalculateStreakAsync(
            dateContext,
            dailyCountMap.ContainsKey(dateContext.Today),
            cancellationToken);

        return new OverviewDailyActivityDto(streakDays, weeklyActivity);
    }

    private async Task<int> CalculateStreakAsync(
        OverviewDateContext dateContext,
        bool hasJournalItemsToday,
        CancellationToken cancellationToken)
    {
        var streak = 0;
        var cursor = hasJournalItemsToday
            ? dateContext.Today
            : dateContext.Today.AddDays(-1);

        while (true)
        {
            var windowStart = cursor.AddDays(-(StreakBatchDays - 1));
            var windowEndExclusive = cursor.AddDays(1);

            var activeDates = await context.JournalItems
                .AsNoTracking()
                .Where(x => x.UserId == userContext.UserId)
                .Where(x => x.CreatedOn >= dateContext.ToUtcStart(windowStart))
                .Where(x => x.CreatedOn < dateContext.ToUtcStart(windowEndExclusive))
                .Select(x => x.CreatedOn)
                .ToListAsync(cancellationToken);

            var activeDateSet = activeDates
                .Select(dateContext.ToLocalDate)
                .ToHashSet();

            while (cursor >= windowStart)
            {
                if (!activeDateSet.Contains(cursor))
                {
                    return streak;
                }

                streak++;
                cursor = cursor.AddDays(-1);
            }
        }
    }
}
