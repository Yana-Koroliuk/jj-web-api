using JAM.Application.Abstractions.Messaging;
using JAM.Application.Overview.GetAiPersonaUsage;
using JAM.Application.Overview.GetDailyActivity;
using JAM.Application.Overview.GetJournalItemCounts;
using JAM.Application.Overview.GetMoodTrends;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class OverviewController(
    IQueryHandler<GetOverviewDailyActivityQuery, OverviewDailyActivityDto> getDailyActivityHandler,
    IQueryHandler<GetOverviewJournalItemCountsQuery, OverviewJournalItemCountsDto> getJournalItemCountsHandler,
    IQueryHandler<GetOverviewMoodTrendsQuery, OverviewMoodTrendsDto> getMoodTrendsHandler,
    IQueryHandler<GetOverviewAiPersonaUsageQuery, OverviewAiPersonaUsageDto> getAiPersonaUsageHandler) : ApiController
{
    [HttpGet("daily-activity")]
    public async Task<IActionResult> GetDailyActivity([FromHeader(Name = "X-Timezone")] string? timezone, CancellationToken cancellationToken)
    {
        var result = await getDailyActivityHandler.Handle(new GetOverviewDailyActivityQuery(timezone), cancellationToken);
        return Ok(result);
    }

    [HttpGet("journal-item-counts")]
    public async Task<IActionResult> GetJournalItemCounts([FromQuery] string? period, [FromHeader(Name = "X-Timezone")] string? timezone, CancellationToken cancellationToken)
    {
        var result = await getJournalItemCountsHandler.Handle(new GetOverviewJournalItemCountsQuery(period, timezone), cancellationToken);
        return Ok(result);
    }

    [HttpGet("mood-trends")]
    public async Task<IActionResult> GetMoodTrends([FromQuery] string? period, [FromHeader(Name = "X-Timezone")] string? timezone, CancellationToken cancellationToken)
    {
        var result = await getMoodTrendsHandler.Handle(new GetOverviewMoodTrendsQuery(period, timezone), cancellationToken);
        return Ok(result);
    }

    [HttpGet("ai-persona-usage")]
    public async Task<IActionResult> GetAiPersonaUsage([FromQuery] string? period, [FromHeader(Name = "X-Timezone")] string? timezone, CancellationToken cancellationToken)
    {
        var result = await getAiPersonaUsageHandler.Handle(new GetOverviewAiPersonaUsageQuery(period, timezone), cancellationToken);
        return Ok(result);
    }
}
