using JAM.Application.Abstractions.Exceptions;
using System.Globalization;
using System.Text.RegularExpressions;

namespace JAM.Application.Overview;

internal static class OverviewPeriodParser
{
    private static readonly Regex WeekPattern = new(@"^week:(\d{4})-W(\d{2})$", RegexOptions.Compiled);
    private static readonly Regex MonthPattern = new(@"^month:(\d{4})-(\d{2})$", RegexOptions.Compiled);
    private static readonly Regex YearPattern = new(@"^year:(\d{4})$", RegexOptions.Compiled);

    internal const string InvalidPeriodMessage = "Period must match week:YYYY-Www, month:YYYY-MM, or year:YYYY.";

    internal static bool TryParse(string value)
    {
        try
        {
            _ = Parse(value);
            return true;
        }
        catch (BadRequestException)
        {
            return false;
        }
    }

    internal static OverviewPeriodSelection ParseOrDefault(
        string? value,
        OverviewDateContext dateContext)
        => string.IsNullOrWhiteSpace(value) ? GetCurrentSelection(dateContext) : Parse(value);

    internal static OverviewPeriodSelection Parse(string value)
    {
        var normalized = value.Trim();

        var weekMatch = WeekPattern.Match(normalized);
        if (weekMatch.Success)
        {
            var year = int.Parse(weekMatch.Groups[1].Value, CultureInfo.InvariantCulture);
            var week = int.Parse(weekMatch.Groups[2].Value, CultureInfo.InvariantCulture);

            if (year < 1)
            {
                throw new BadRequestException("Week period must reference a valid ISO week.");
            }

            var maxWeeks = ISOWeek.GetWeeksInYear(year);
            if (week < 1 || week > maxWeeks)
            {
                throw new BadRequestException("Week period must reference a valid ISO week.");
            }

            return new OverviewPeriodSelection(
                OverviewPeriodMode.Week,
                new OverviewIsoWeekReference(year, week));
        }

        var monthMatch = MonthPattern.Match(normalized);
        if (monthMatch.Success)
        {
            var year = int.Parse(monthMatch.Groups[1].Value, CultureInfo.InvariantCulture);
            var month = int.Parse(monthMatch.Groups[2].Value, CultureInfo.InvariantCulture);

            if (year < 1 || month is < 1 or > 12)
            {
                throw new BadRequestException("Month period must reference a valid month.");
            }

            return new OverviewPeriodSelection(
                OverviewPeriodMode.Month,
                MonthRef: new OverviewCalendarMonthReference(year, month));
        }

        var yearMatch = YearPattern.Match(normalized);
        if (yearMatch.Success)
        {
            var year = int.Parse(yearMatch.Groups[1].Value, CultureInfo.InvariantCulture);
            if (year < 1)
            {
                throw new BadRequestException("Year period must reference a valid year.");
            }

            return new OverviewPeriodSelection(
                OverviewPeriodMode.Year,
                Year: year);
        }

        throw new BadRequestException(InvalidPeriodMessage);
    }

    internal static OverviewPeriodSelection GetCurrentSelection(OverviewDateContext dateContext)
    {
        var today = dateContext.Today.ToDateTime(TimeOnly.MinValue);
        return new OverviewPeriodSelection(
            OverviewPeriodMode.Week,
            GetIsoWeekInfo(today));
    }

    internal static OverviewPeriodContext GetPeriodContext(
        OverviewPeriodSelection selection,
        OverviewDateContext dateContext)
        => selection.Mode switch
        {
            OverviewPeriodMode.Week => BuildWeekContext(selection.WeekRef!, dateContext),
            OverviewPeriodMode.Month => BuildMonthContext(selection.MonthRef!, dateContext),
            OverviewPeriodMode.Year => BuildYearContext(selection.Year!.Value, dateContext),
            _ => throw new BadRequestException("Unsupported period mode.")
        };

    internal static OverviewIsoWeekReference GetIsoWeekInfo(DateTime localDate)
        => new(ISOWeek.GetYear(localDate), ISOWeek.GetWeekOfYear(localDate));

    internal static string ToLocalDayKey(DateOnly localDate)
        => localDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string ToLocalMonthKey(DateOnly localDate)
        => localDate.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    private static OverviewPeriodContext BuildWeekContext(
        OverviewIsoWeekReference weekRef,
        OverviewDateContext dateContext)
    {
        var weekStart = DateOnly.FromDateTime(ISOWeek.ToDateTime(weekRef.Year, weekRef.Week, DayOfWeek.Monday));
        var nextWeekStart = weekStart.AddDays(7);
        var buckets = Enumerable.Range(0, 7)
            .Select(offset => weekStart.AddDays(offset))
            .Select(day => new OverviewPeriodBucket(
                ToLocalDayKey(day),
                day))
            .ToList();

        return new OverviewPeriodContext
        {
            Buckets = buckets,
            UtcRangeStart = dateContext.ToUtcStart(weekStart),
            UtcRangeEndExclusive = dateContext.ToUtcStart(nextWeekStart),
            GetBucketKey = createdOn => ToLocalDayKey(dateContext.ToLocalDate(createdOn))
        };
    }

    private static OverviewPeriodContext BuildMonthContext(
        OverviewCalendarMonthReference monthRef,
        OverviewDateContext dateContext)
    {
        var monthStart = new DateOnly(monthRef.Year, monthRef.Month, 1);
        var nextMonthStart = monthStart.AddMonths(1);
        var daysInMonth = DateTime.DaysInMonth(monthRef.Year, monthRef.Month);
        var buckets = Enumerable.Range(0, daysInMonth)
            .Select(offset => monthStart.AddDays(offset))
            .Select(day => new OverviewPeriodBucket(
                ToLocalDayKey(day),
                day))
            .ToList();

        return new OverviewPeriodContext
        {
            Buckets = buckets,
            UtcRangeStart = dateContext.ToUtcStart(monthStart),
            UtcRangeEndExclusive = dateContext.ToUtcStart(nextMonthStart),
            GetBucketKey = createdOn => ToLocalDayKey(dateContext.ToLocalDate(createdOn))
        };
    }

    private static OverviewPeriodContext BuildYearContext(
        int year,
        OverviewDateContext dateContext)
    {
        var yearStart = new DateOnly(year, 1, 1);
        var nextYearStart = yearStart.AddYears(1);
        var buckets = Enumerable.Range(1, 12)
            .Select(month => new DateOnly(year, month, 1))
            .Select(monthDate => new OverviewPeriodBucket(
                ToLocalMonthKey(monthDate),
                monthDate))
            .ToList();

        return new OverviewPeriodContext
        {
            Buckets = buckets,
            UtcRangeStart = dateContext.ToUtcStart(yearStart),
            UtcRangeEndExclusive = dateContext.ToUtcStart(nextYearStart),
            GetBucketKey = createdOn => ToLocalMonthKey(dateContext.ToLocalDate(createdOn))
        };
    }
}
