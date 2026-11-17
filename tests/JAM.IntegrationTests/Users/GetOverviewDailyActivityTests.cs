using JAM.Domain.Abstractions;
using JAM.IntegrationTests.Abstractions;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Users;

public class GetOverviewDailyActivityTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetDailyActivity_Should_ReturnWeeklyActivityWithSevenDays()
    {
        var response = await GetDailyActivityAsync(timezone: "UTC");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<OverviewDailyActivityResponse>();

        Assert.NotNull(result);
        Assert.Equal(7, result!.WeeklyActivity.Count);
        Assert.True(result.StreakDays >= 0);
    }

    [Fact]
    public async Task GetDailyActivity_Should_ReturnCorrectStreakAndJournalItemCount()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Daily");
        var todayFirst = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry 1");
        var todaySecond = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry 2");
        var yesterday = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Yesterday");
        var twoDaysAgo = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Two days ago");

        var utcToday = DateTimeOffset.UtcNow.UtcDateTime.Date;

        await SetCreatedOnAsync(
            (todayFirst, new DateTimeOffset(utcToday.AddHours(8), TimeSpan.Zero)),
            (todaySecond, new DateTimeOffset(utcToday.AddHours(14), TimeSpan.Zero)),
            (yesterday, new DateTimeOffset(utcToday.AddDays(-1).AddHours(10), TimeSpan.Zero)),
            (twoDaysAgo, new DateTimeOffset(utcToday.AddDays(-2).AddHours(9), TimeSpan.Zero)));

        var response = await GetDailyActivityAsync(timezone: "UTC");
        var result = await response.Content.ReadFromJsonAsync<OverviewDailyActivityResponse>();

        Assert.NotNull(result);
        Assert.Equal(3, result!.StreakDays);

        var todayActivity = result.WeeklyActivity.Last();
        Assert.Equal(2, todayActivity.JournalItemCount);
        Assert.Equal(DateOnly.FromDateTime(utcToday), todayActivity.Date);
    }

    [Fact]
    public async Task GetDailyActivity_Should_ReturnBadRequest_When_TimezoneIsInvalid()
    {
        var response = await GetDailyActivityAsync(timezone: "Mars/OlympusMons");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<HttpResponseMessage> GetDailyActivityAsync(string? timezone = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/overview/daily-activity");
        if (!string.IsNullOrWhiteSpace(timezone))
            request.Headers.Add("X-Timezone", timezone);
        return await Client.SendAsync(request);
    }

    private async Task SetCreatedOnAsync(params (AuditableEntity Entity, DateTimeOffset CreatedOn)[] updates)
    {
        foreach (var (entity, createdOn) in updates)
            entity.CreatedOn = createdOn;
        await DbContext.SaveChangesAsync();
    }

    private record OverviewDailyActivityResponse(int StreakDays, IReadOnlyList<WeeklyActivityDay> WeeklyActivity);
    private record WeeklyActivityDay(DateOnly Date, int JournalItemCount);
}
