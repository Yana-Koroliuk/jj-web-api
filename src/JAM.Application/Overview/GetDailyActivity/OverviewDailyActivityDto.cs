namespace JAM.Application.Overview.GetDailyActivity;

public record OverviewDailyActivityDto(
    int StreakDays,
    IReadOnlyList<WeeklyActivityDayDto> WeeklyActivity);

public record WeeklyActivityDayDto(
    DateOnly Date,
    int JournalItemCount);
