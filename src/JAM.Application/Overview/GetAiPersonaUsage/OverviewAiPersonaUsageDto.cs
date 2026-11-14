namespace JAM.Application.Overview.GetAiPersonaUsage;

public record OverviewAiPersonaUsageDto(
    IReadOnlyList<AiPersonaUsageBucketDto> ChartData);

public sealed class AiPersonaUsageBucketDto
{
    public required string BucketKey { get; init; }
    public required DateOnly BucketDate { get; init; }
    public required int Total { get; init; }
    public IReadOnlyList<AiPersonaUsageBucketValueDto> Values { get; init; } = [];
}

public record AiPersonaUsageBucketValueDto(
    int SeriesId,
    int Value);
