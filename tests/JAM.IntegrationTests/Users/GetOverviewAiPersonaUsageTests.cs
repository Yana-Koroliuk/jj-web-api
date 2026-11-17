using JAM.Domain.AiPersonas;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.WebUtilities;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Users;

public class GetOverviewAiPersonaUsageTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetAiPersonaUsage_Should_ReturnChartDataForDefaultWeek()
    {
        var response = await GetAiPersonaUsageAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<AiPersonaUsageResponse>();
        Assert.NotNull(result);
        Assert.Equal(7, result!.ChartData.Count);
    }

    [Fact]
    public async Task GetAiPersonaUsage_Should_ReturnAllSeries()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Persona Test Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry for mentor test");

        var now = DateTime.UtcNow;
        var isoYear = ISOWeek.GetYear(now);
        var isoWeek = ISOWeek.GetWeekOfYear(now);
        var period = $"week:{isoYear}-W{isoWeek:D2}";

        // Create 4 personas with descending analysis counts
        var personas = new List<(int Id, string Name)>();
        for (var i = 1; i <= 4; i++)
        {
            var persona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: $"Persona {i}", type: AiPersonaType.Archetype);
            personas.Add((persona.Id, persona.Name));
        }

        // Give each persona a distinct count so ordering is deterministic (4, 3, 2, 1)
        for (var i = 0; i < personas.Count; i++)
        {
            var count = personas.Count - i;
            for (var j = 0; j < count; j++)
            {
                await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, personas[i].Id, insights: $"Insight {i}-{j}");
            }
        }

        var response = await GetAiPersonaUsageAsync(period: period);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<AiPersonaUsageResponse>();
        Assert.NotNull(result);

        Assert.NotEmpty(result!.ChartData);
        Assert.Equal(10, result.ChartData.Sum(x => x.Total));

        var returnedSeriesIds = result.ChartData
            .SelectMany(x => x.Values)
            .Select(x => x.SeriesId)
            .Distinct()
            .Order()
            .ToArray();
        var expectedSeriesIds = personas
            .Select(x => x.Id)
            .Order()
            .ToArray();

        Assert.Equal(expectedSeriesIds, returnedSeriesIds);
    }

    [Fact]
    public async Task GetAiPersonaUsage_Should_ReturnNoColorField()
    {
        var response = await GetAiPersonaUsageAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("\"color\"", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAiPersonaUsage_Should_ReturnBadRequest_WhenPeriodInvalid()
    {
        var response = await GetAiPersonaUsageAsync(period: "week:2026-W99");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetAiPersonaUsage_Should_RespectYearPeriod()
    {
        var year = DateTime.UtcNow.Year;
        var period = $"year:{year}";

        var response = await GetAiPersonaUsageAsync(period: period);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<AiPersonaUsageResponse>();
        Assert.NotNull(result);
        Assert.Equal(12, result!.ChartData.Count);
    }

    private async Task<HttpResponseMessage> GetAiPersonaUsageAsync(string? period = null, string? timezone = null)
    {
        var query = new Dictionary<string, string?>();
        if (!string.IsNullOrWhiteSpace(period)) query["period"] = period;
        var request = new HttpRequestMessage(HttpMethod.Get,
            QueryHelpers.AddQueryString("/api/overview/ai-persona-usage", query!));
        if (!string.IsNullOrWhiteSpace(timezone)) request.Headers.Add("X-Timezone", timezone);
        return await Client.SendAsync(request);
    }

    private sealed class AiPersonaUsageResponse
    {
        public List<AiPersonaUsageBucketResponse> ChartData { get; set; } = [];
    }

    private sealed class AiPersonaUsageBucketResponse
    {
        public string BucketKey { get; set; } = string.Empty;
        public string BucketDate { get; set; } = string.Empty;
        public int Total { get; set; }
        public List<AiPersonaUsageBucketValueResponse> Values { get; set; } = [];
    }
    private sealed class AiPersonaUsageBucketValueResponse
    {
        public int SeriesId { get; set; }
        public int Value { get; set; }
    }
}
