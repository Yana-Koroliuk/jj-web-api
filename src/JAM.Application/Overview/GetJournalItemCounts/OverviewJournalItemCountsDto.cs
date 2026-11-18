namespace JAM.Application.Overview.GetJournalItemCounts;

public record OverviewJournalItemCountsDto(
    IReadOnlyList<JournalItemCountsBucketDto> ChartData);

public sealed class JournalItemCountsBucketDto
{
    public required string BucketKey { get; init; }
    public required DateOnly BucketDate { get; init; }
    public required int Total { get; init; }
    public IReadOnlyList<JournalItemCountsBucketValueDto> Values { get; init; } = [];
}

public record JournalItemCountsBucketValueDto(
    int SeriesId,
    int Value);
