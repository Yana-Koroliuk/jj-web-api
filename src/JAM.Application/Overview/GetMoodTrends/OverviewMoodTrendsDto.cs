namespace JAM.Application.Overview.GetMoodTrends;

public record OverviewMoodTrendsDto(
    IReadOnlyList<MoodTrendBucketDto> ChartData,
    double? AverageMood,
    int RatedJournalItemsCount);

public record MoodTrendBucketDto(
    string BucketKey,
    DateOnly BucketDate,
    double? AverageMood,
    int RatedJournalItems);
