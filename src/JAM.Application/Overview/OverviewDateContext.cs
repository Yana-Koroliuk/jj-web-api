namespace JAM.Application.Overview;

internal sealed class OverviewDateContext
{
    public OverviewDateContext(TimeZoneInfo timeZone, DateTimeOffset nowUtc)
    {
        TimeZone = timeZone;
        NowUtc = nowUtc;
        Today = ToLocalDate(nowUtc);
    }

    public TimeZoneInfo TimeZone { get; }

    public DateTimeOffset NowUtc { get; }

    public DateOnly Today { get; }

    public DateOnly ToLocalDate(DateTimeOffset value)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(value, TimeZone).Date);

    public DateTimeOffset ToUtcStart(DateOnly localDate)
    {
        var localDateTime = localDate.ToDateTime(TimeOnly.MinValue);
        var utcDateTime = TimeZoneInfo.ConvertTimeToUtc(localDateTime, TimeZone);
        return new DateTimeOffset(utcDateTime, TimeSpan.Zero);
    }
}
