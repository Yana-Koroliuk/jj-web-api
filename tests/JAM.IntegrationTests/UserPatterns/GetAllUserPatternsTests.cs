using JAM.Application.DTOs;
using JAM.Domain.UserPatterns;
using JAM.IntegrationTests.Abstractions;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.UserPatterns;

public class GetAllUserPatternsTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetAll_Should_ReturnOnlyCurrentUsersPatterns()
    {
        await TestDataSeeder.AddUserPatternAsync(DbContext, title: "Current User Pattern");

        var otherUserPattern = new UserPattern
        {
            UserId = Guid.Empty,
            Title = "Other User Pattern",
            Summary = "Should not be visible.",
            Category = "focus",
            Status = UserPatternStatus.Active,
            ConfidenceScore = 70,
            FirstSeenOn = DateTimeOffset.UtcNow,
            LastSeenOn = DateTimeOffset.UtcNow,
            EvidenceCount = 0,
            PatternKey = "other-user-pattern"
        };

        await DbContext.UserPatterns.AddAsync(otherUserPattern);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync("/api/user-patterns");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var userPatternDtos = await response.Content.ReadFromJsonAsync<List<UserPatternDto>>();
        Assert.NotNull(userPatternDtos);
        Assert.Single(userPatternDtos);
        Assert.Equal("Current User Pattern", userPatternDtos[0].Title);
    }

    [Fact]
    public async Task GetAll_Should_ReturnAllStatuses_ForCurrentUser()
    {
        await TestDataSeeder.AddUserPatternAsync(DbContext, title: "Active Pattern", status: UserPatternStatus.Active);
        await TestDataSeeder.AddUserPatternAsync(DbContext, title: "Archived Pattern", status: UserPatternStatus.Archived);

        var response = await Client.GetAsync("/api/user-patterns");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var userPatternDtos = await response.Content.ReadFromJsonAsync<List<UserPatternDto>>();
        Assert.NotNull(userPatternDtos);
        Assert.Equal(2, userPatternDtos.Count);
        Assert.Contains(userPatternDtos, x => x.Status == UserPatternStatus.Active);
        Assert.Contains(userPatternDtos, x => x.Status == UserPatternStatus.Archived);
    }

    [Fact]
    public async Task GetAll_Should_ReturnPatternsOrderedByLastSeenOnDescending()
    {
        var olderPattern = await TestDataSeeder.AddUserPatternAsync(DbContext, title: "Older Pattern");
        var newerPattern = await TestDataSeeder.AddUserPatternAsync(DbContext, title: "Newer Pattern");

        olderPattern.LastSeenOn = DateTimeOffset.UtcNow.AddDays(-2);
        newerPattern.LastSeenOn = DateTimeOffset.UtcNow.AddDays(-1);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync("/api/user-patterns");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var userPatternDtos = await response.Content.ReadFromJsonAsync<List<UserPatternDto>>();
        Assert.NotNull(userPatternDtos);
        Assert.Equal(2, userPatternDtos.Count);
        Assert.Equal("Newer Pattern", userPatternDtos[0].Title);
        Assert.Equal("Older Pattern", userPatternDtos[1].Title);
    }

    [Fact]
    public async Task GetAll_Should_ReturnEmptyList_WhenUserHasNoPatterns()
    {
        var response = await Client.GetAsync("/api/user-patterns");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var userPatternDtos = await response.Content.ReadFromJsonAsync<List<UserPatternDto>>();
        Assert.NotNull(userPatternDtos);
        Assert.Empty(userPatternDtos);
    }

    [Fact]
    public async Task GetAll_Should_MapSummaryFieldsCorrectly()
    {
        var expectedLastSeenOn = DateTimeOffset.UtcNow.AddHours(-3);
        var userPattern = await TestDataSeeder.AddUserPatternAsync(
            DbContext,
            title: "Pressure avoidance loop",
            summary: "Pressure tends to trigger hesitation.",
            category: "focus",
            status: UserPatternStatus.Archived,
            confidenceScore: 91);
        userPattern.EvidenceCount = 3;
        userPattern.LastSeenOn = expectedLastSeenOn;
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync("/api/user-patterns");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var userPatternDtos = await response.Content.ReadFromJsonAsync<List<UserPatternDto>>();
        Assert.NotNull(userPatternDtos);
        var patternDto = Assert.Single(userPatternDtos);
        Assert.Equal(userPattern.Id, patternDto.Id);
        Assert.Equal("Pressure avoidance loop", patternDto.Title);
        Assert.Equal("Pressure tends to trigger hesitation.", patternDto.Summary);
        Assert.Equal("focus", patternDto.Category);
        Assert.Equal(UserPatternStatus.Archived, patternDto.Status);
        Assert.Equal(91, patternDto.ConfidenceScore);
        Assert.Equal(3, patternDto.EvidenceCount);
        Assert.Equal(expectedLastSeenOn, patternDto.LastSeenOn);
    }
}
