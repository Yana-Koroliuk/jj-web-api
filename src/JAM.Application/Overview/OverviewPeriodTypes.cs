namespace JAM.Application.Overview;

internal enum OverviewPeriodMode
{
    Week,
    Month,
    Year
}

internal sealed record OverviewIsoWeekReference(
    int Year,
    int Week);

internal sealed record OverviewCalendarMonthReference(
    int Year,
    int Month);

internal sealed record OverviewPeriodSelection(
    OverviewPeriodMode Mode,
    OverviewIsoWeekReference? WeekRef = null,
    OverviewCalendarMonthReference? MonthRef = null,
    int? Year = null);

internal sealed record OverviewPeriodBucket(
    string Key,
    DateOnly Date);

internal sealed class OverviewPeriodContext
{
    public required IReadOnlyList<OverviewPeriodBucket> Buckets { get; init; }

    public required DateTimeOffset UtcRangeStart { get; init; }

    public required DateTimeOffset UtcRangeEndExclusive { get; init; }

    public required Func<DateTimeOffset, string> GetBucketKey { get; init; }
}
