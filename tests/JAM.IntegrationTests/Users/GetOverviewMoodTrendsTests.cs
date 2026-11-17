using JAM.Domain.Abstractions;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.WebUtilities;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Users;

public class GetOverviewMoodTrendsTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetMoodTrends_Should_ReturnChartDataForDefaultWeek()
    {
        var response = await GetMoodTrendsAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<OverviewMoodTrendsResponse>();
        Assert.NotNull(result);
        Assert.Equal(7, result!.ChartData.Count);
    }

    [Fact]
    public async Task GetMoodTrends_Should_ReturnAverageMoodAndRatedCount()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Mood Journal");
        await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Good day", mood: 3);
        await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Great day", mood: 5);

        var now = DateTime.UtcNow;
        var isoYear = ISOWeek.GetYear(now);
        var isoWeek = ISOWeek.GetWeekOfYear(now);
        var period = $"week:{isoYear}-W{isoWeek:D2}";

        var response = await GetMoodTrendsAsync(period: period);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<OverviewMoodTrendsResponse>();
        Assert.NotNull(result);
        Assert.Equal(4.0, result!.AverageMood);
        Assert.Equal(2, result.RatedJournalItemsCount);
    }

    [Fact]
    public async Task GetMoodTrends_Should_IgnoreItemsWithoutMood()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Mixed Journal");
        await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Has mood", mood: 4);
        await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "No mood");
        await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Also has mood", mood: 2);

        var now = DateTime.UtcNow;
        var isoYear = ISOWeek.GetYear(now);
        var isoWeek = ISOWeek.GetWeekOfYear(now);
        var period = $"week:{isoYear}-W{isoWeek:D2}";

        var response = await GetMoodTrendsAsync(period: period);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<OverviewMoodTrendsResponse>();
        Assert.NotNull(result);
        Assert.Equal(2, result!.RatedJournalItemsCount);
        Assert.Equal(3.0, result.AverageMood);
    }

    [Fact]
    public async Task GetMoodTrends_Should_ReturnBadRequest_WhenPeriodInvalid()
    {
        var response = await GetMoodTrendsAsync(period: "week:2026-W99");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<HttpResponseMessage> GetMoodTrendsAsync(string? period = null, string? timezone = null)
    {
        var query = new Dictionary<string, string?>();
        if (!string.IsNullOrWhiteSpace(period)) query["period"] = period;
        var request = new HttpRequestMessage(HttpMethod.Get,
            QueryHelpers.AddQueryString("/api/overview/mood-trends", query!));
        if (!string.IsNullOrWhiteSpace(timezone)) request.Headers.Add("X-Timezone", timezone);
        return await Client.SendAsync(request);
    }

    private sealed class OverviewMoodTrendsResponse
    {
        public List<MoodTrendBucketResponse> ChartData { get; set; } = [];
        public double? AverageMood { get; set; }
        public int RatedJournalItemsCount { get; set; }
    }

    private sealed class MoodTrendBucketResponse
    {
        public string BucketKey { get; set; } = string.Empty;
        public string BucketDate { get; set; } = string.Empty;
        public double? AverageMood { get; set; }
        public int RatedJournalItems { get; set; }
    }
}
