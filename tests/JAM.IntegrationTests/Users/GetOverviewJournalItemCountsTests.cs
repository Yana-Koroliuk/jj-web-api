using JAM.Domain.Abstractions;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.WebUtilities;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Users;

public class GetOverviewJournalItemCountsTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetJournalItemCounts_Should_ReturnChartDataForDefaultWeek()
    {
        var response = await GetJournalItemCountsAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<OverviewJournalItemCountsResponse>();
        Assert.NotNull(result);
        Assert.Equal(7, result!.ChartData.Count);
    }

    [Fact]
    public async Task GetJournalItemCounts_Should_ReturnMonthBuckets_WhenMonthPeriod()
    {
        var now = DateTime.UtcNow;
        var period = $"month:{now.Year}-{now.Month:D2}";
        var expectedDays = DateTime.DaysInMonth(now.Year, now.Month);

        var response = await GetJournalItemCountsAsync(period: period);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<OverviewJournalItemCountsResponse>();
        Assert.NotNull(result);
        Assert.Equal(expectedDays, result!.ChartData.Count);
    }

    [Fact]
    public async Task GetJournalItemCounts_Should_ReturnAllSeries_WithoutOtherAggregation()
    {
        var journals = new List<(int Id, string Name)>();
        for (var i = 1; i <= 6; i++)
        {
            var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: $"Journal {i}");
            journals.Add((journal.Id, journal.Name));
        }

        // Give journals descending journal item counts so ordering is deterministic
        for (var i = 0; i < journals.Count; i++)
        {
            var journalItemCount = (journals.Count - i) * 2;
            for (var j = 0; j < journalItemCount; j++)
            {
                await TestDataSeeder.AddJournalItemAsync(DbContext, journals[i].Id, contentPlain: $"Entry {j}");
            }
        }

        var now = DateTime.UtcNow;
        var isoYear = ISOWeek.GetYear(now);
        var isoWeek = ISOWeek.GetWeekOfYear(now);
        var period = $"week:{isoYear}-W{isoWeek:D2}";

        var response = await GetJournalItemCountsAsync(period: period);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<OverviewJournalItemCountsResponse>();
        Assert.NotNull(result);

        Assert.NotEmpty(result!.ChartData);
        Assert.Equal(42, result.ChartData.Sum(x => x.Total));

        var returnedSeriesIds = result.ChartData
            .SelectMany(x => x.Values)
            .Select(x => x.SeriesId)
            .Distinct()
            .Order()
            .ToArray();
        var expectedSeriesIds = journals
            .Select(x => x.Id)
            .Order()
            .ToArray();

        Assert.Equal(expectedSeriesIds, returnedSeriesIds);
    }

    [Fact]
    public async Task GetJournalItemCounts_Should_ReturnBadRequest_WhenPeriodInvalid()
    {
        var response = await GetJournalItemCountsAsync(period: "week:2026-W99");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetJournalItemCounts_Should_UseTimezoneLocalMonthBoundaries()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Timezone Journal");
        var included = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Included");
        var excluded = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Excluded");

        included.CreatedOn = new DateTimeOffset(
            TimeZoneInfo.ConvertTimeToUtc(
                new DateTime(2026, 3, 1, 0, 30, 0, DateTimeKind.Unspecified),
                timeZone),
            TimeSpan.Zero);
        excluded.CreatedOn = new DateTimeOffset(
            TimeZoneInfo.ConvertTimeToUtc(
                new DateTime(2026, 2, 28, 23, 30, 0, DateTimeKind.Unspecified),
                timeZone),
            TimeSpan.Zero);
        await DbContext.SaveChangesAsync();

        var response = await GetJournalItemCountsAsync(period: "month:2026-03", timezone: "Europe/Warsaw");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<OverviewJournalItemCountsResponse>();

        Assert.NotNull(result);
        Assert.Equal(31, result!.ChartData.Count);
        Assert.Equal(1, result.ChartData.Sum(x => x.Total));
        Assert.Equal(1, result.ChartData.Single(x => x.BucketKey == "2026-03-01").Total);
    }

    private async Task<HttpResponseMessage> GetJournalItemCountsAsync(string? period = null, string? timezone = null)
    {
        var query = new Dictionary<string, string?>();
        if (!string.IsNullOrWhiteSpace(period)) query["period"] = period;
        var request = new HttpRequestMessage(HttpMethod.Get,
            QueryHelpers.AddQueryString("/api/overview/journal-item-counts", query!));
        if (!string.IsNullOrWhiteSpace(timezone)) request.Headers.Add("X-Timezone", timezone);
        return await Client.SendAsync(request);
    }

    private sealed class OverviewJournalItemCountsResponse
    {
        public List<JournalItemCountsBucketResponse> ChartData { get; set; } = [];
    }

    private sealed class JournalItemCountsBucketResponse
    {
        public string BucketKey { get; set; } = string.Empty;
        public string BucketDate { get; set; } = string.Empty;
        public int Total { get; set; }
        public List<JournalItemCountsBucketValueResponse> Values { get; set; } = [];
    }
    private sealed class JournalItemCountsBucketValueResponse
    {
        public int SeriesId { get; set; }
        public int Value { get; set; }
    }
}
