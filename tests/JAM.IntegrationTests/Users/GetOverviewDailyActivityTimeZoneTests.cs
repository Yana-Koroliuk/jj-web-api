using JAM.IntegrationTests.Abstractions;
using JAM.Domain.JournalItems;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Users;

public class GetOverviewDailyActivityTimeZoneTests(DailyActivityFixedTimeWebApplicationFactory factory)
    : BaseIntegrationTest(factory), IClassFixture<DailyActivityFixedTimeWebApplicationFactory>
{
    [Fact]
    public async Task GetDailyActivity_Should_CalculateStreakAcrossDstUsingLocalDates()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "DST Journal");
        var march8 = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "March 8");
        var march9 = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "March 9");
        var march10 = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "March 10");

        march8.CreatedOn = new DateTimeOffset(
            TimeZoneInfo.ConvertTimeToUtc(
                new DateTime(2026, 3, 8, 1, 30, 0, DateTimeKind.Unspecified),
                timeZone),
            TimeSpan.Zero);
        march9.CreatedOn = new DateTimeOffset(
            TimeZoneInfo.ConvertTimeToUtc(
                new DateTime(2026, 3, 9, 0, 30, 0, DateTimeKind.Unspecified),
                timeZone),
            TimeSpan.Zero);
        march10.CreatedOn = new DateTimeOffset(
            TimeZoneInfo.ConvertTimeToUtc(
                new DateTime(2026, 3, 10, 0, 30, 0, DateTimeKind.Unspecified),
                timeZone),
            TimeSpan.Zero);
        await DbContext.SaveChangesAsync();

        var response = await GetDailyActivityAsync("America/New_York");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<OverviewDailyActivityResponse>();

        Assert.NotNull(result);
        Assert.Equal(3, result!.StreakDays);
        Assert.Equal(1, result.WeeklyActivity.Single(x => x.Date == new DateOnly(2026, 3, 10)).JournalItemCount);
        Assert.Equal(1, result.WeeklyActivity.Single(x => x.Date == new DateOnly(2026, 3, 8)).JournalItemCount);
    }

    [Fact]
    public async Task GetDailyActivity_Should_ReturnStreakLongerThanOneYear()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Long Streak Journal");
        var fixedUtcNow = new DateTimeOffset(2026, 3, 10, 14, 0, 0, TimeSpan.Zero);

        var journalItems = Enumerable.Range(0, 370)
            .Select(offset => new JournalItem
            {
                UserId = TestDataSeeder.TestUserGuid,
                JournalId = journal.Id,
                ContentPlain = $"Entry {offset}",
                ContentJson = "{}"
            })
            .ToList();

        DbContext.JournalItems.AddRange(journalItems);
        await DbContext.SaveChangesAsync();

        for (var offset = 0; offset < journalItems.Count; offset++)
        {
            journalItems[offset].CreatedOn = new DateTimeOffset(
                fixedUtcNow.UtcDateTime.Date.AddDays(-offset).AddHours(8),
                TimeSpan.Zero);
        }

        await DbContext.SaveChangesAsync();

        var response = await GetDailyActivityAsync("UTC");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<OverviewDailyActivityResponse>();

        Assert.NotNull(result);
        Assert.Equal(370, result!.StreakDays);
    }

    [Fact]
    public async Task GetDailyActivity_Should_IgnoreOlderSparseHistory_When_CalculatingCurrentStreak()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Current Streak Journal");
        var fixedUtcNow = new DateTimeOffset(2026, 3, 10, 14, 0, 0, TimeSpan.Zero);

        var streakEntries = Enumerable.Range(0, 45)
            .Select(offset => new JournalItem
            {
                UserId = TestDataSeeder.TestUserGuid,
                JournalId = journal.Id,
                ContentPlain = $"Recent streak {offset}",
                ContentJson = "{}"
            })
            .ToList();

        var sparseHistoryEntries = new[]
        {
            new JournalItem
            {
                UserId = TestDataSeeder.TestUserGuid,
                JournalId = journal.Id,
                ContentPlain = "Old 1",
                ContentJson = "{}"
            },
            new JournalItem
            {
                UserId = TestDataSeeder.TestUserGuid,
                JournalId = journal.Id,
                ContentPlain = "Old 2",
                ContentJson = "{}"
            },
            new JournalItem
            {
                UserId = TestDataSeeder.TestUserGuid,
                JournalId = journal.Id,
                ContentPlain = "Old 3",
                ContentJson = "{}"
            }
        };

        DbContext.JournalItems.AddRange(streakEntries);
        DbContext.JournalItems.AddRange(sparseHistoryEntries);
        await DbContext.SaveChangesAsync();

        for (var offset = 0; offset < streakEntries.Count; offset++)
        {
            streakEntries[offset].CreatedOn = new DateTimeOffset(
                fixedUtcNow.UtcDateTime.Date.AddDays(-offset).AddHours(8),
                TimeSpan.Zero);
        }

        sparseHistoryEntries[0].CreatedOn = new DateTimeOffset(2025, 1, 15, 9, 0, 0, TimeSpan.Zero);
        sparseHistoryEntries[1].CreatedOn = new DateTimeOffset(2024, 6, 10, 9, 0, 0, TimeSpan.Zero);
        sparseHistoryEntries[2].CreatedOn = new DateTimeOffset(2023, 2, 5, 9, 0, 0, TimeSpan.Zero);

        await DbContext.SaveChangesAsync();

        var response = await GetDailyActivityAsync("UTC");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<OverviewDailyActivityResponse>();

        Assert.NotNull(result);
        Assert.Equal(45, result!.StreakDays);
    }

    private async Task<HttpResponseMessage> GetDailyActivityAsync(string timezone)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/overview/daily-activity");
        request.Headers.Add("X-Timezone", timezone);
        return await Client.SendAsync(request);
    }

    private sealed record OverviewDailyActivityResponse(int StreakDays, IReadOnlyList<WeeklyActivityDay> WeeklyActivity);
    private sealed record WeeklyActivityDay(DateOnly Date, int JournalItemCount);
}

public sealed class DailyActivityFixedTimeWebApplicationFactory : CustomWebApplicationFactory
{
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 3, 10, 14, 0, 0, TimeSpan.Zero);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll(typeof(TimeProvider));
            services.AddSingleton<TimeProvider>(new FixedTimeProvider(FixedUtcNow));
        });
    }
}
