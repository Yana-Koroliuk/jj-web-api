using JAM.Domain.JournalItems;
using JAM.Domain.Journals;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace JAM.IntegrationTests.UserPatterns;

public class CreateUserPatternsTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Create_Should_CreatePatterns_When_ExtractionIsValid()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Pattern Extraction Journal");
        await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns every morning");
        var currentJournalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns again tonight. [FORCE_PATTERN_VALID]");

        var response = await Client.PostAsync($"/api/journal-items/{currentJournalItem.Id}/user-patterns", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, await response.Content.ReadFromJsonAsync<int>());

        var createdPattern = await DbContext.UserPatterns
            .AsNoTracking()
            .SingleAsync();
        Assert.Equal("Pressure avoidance loop", createdPattern.Title);
        Assert.Equal(2, createdPattern.EvidenceCount);

        var patternEvidence = await DbContext.UserPatternEvidence
            .AsNoTracking()
            .Where(x => x.UserPatternId == createdPattern.Id)
            .OrderBy(x => x.JournalItemId)
            .ToListAsync();
        Assert.Equal(2, patternEvidence.Count);
        Assert.Equal(1, await DbContext.UserPatternQuotaUsages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task Create_Should_ReturnZero_When_ExtractionTimesOut()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Timeout Pattern Journal");
        var currentJournalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns again tonight. [FORCE_PATTERN_TIMEOUT]");

        var response = await Client.PostAsync($"/api/journal-items/{currentJournalItem.Id}/user-patterns", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, await response.Content.ReadFromJsonAsync<int>());
        Assert.Equal(0, await DbContext.UserPatterns.AsNoTracking().CountAsync());
        Assert.Equal(1, await DbContext.UserPatternQuotaUsages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task Create_Should_ReturnZero_When_ExtractionProviderFails()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Provider Failure Journal");
        var currentJournalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns again tonight. [FORCE_PATTERN_PROVIDER_EXCEPTION]");

        var response = await Client.PostAsync($"/api/journal-items/{currentJournalItem.Id}/user-patterns", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, await response.Content.ReadFromJsonAsync<int>());
        Assert.Equal(0, await DbContext.UserPatterns.AsNoTracking().CountAsync());
        Assert.Equal(1, await DbContext.UserPatternQuotaUsages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task Create_Should_ReturnZero_When_ExtractionReturnsInvalidCandidates()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Invalid Pattern Journal");
        var currentJournalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns tonight. [FORCE_PATTERN_SINGLE_ENTRY]");

        var response = await Client.PostAsync($"/api/journal-items/{currentJournalItem.Id}/user-patterns", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, await response.Content.ReadFromJsonAsync<int>());
        Assert.Equal(0, await DbContext.UserPatterns.AsNoTracking().CountAsync());
        Assert.Equal(1, await DbContext.UserPatternQuotaUsages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_JournalItemIdIsInvalid()
    {
        var response = await Client.PostAsync("/api/journal-items/0/user-patterns", content: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
        Assert.Equal(0, await DbContext.UserPatternQuotaUsages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task Create_Should_ReturnNotFound_When_JournalItemDoesNotExist()
    {
        var response = await Client.PostAsync($"/api/journal-items/{int.MaxValue}/user-patterns", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, await DbContext.UserPatternQuotaUsages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task Create_Should_ReturnNotFound_When_JournalItemIsNotOwnedByCurrentUser()
    {
        var journal = new Journal
        {
            Name = "Other User Journal",
            UserId = Guid.Empty
        };
        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItem = new JournalItem
        {
            UserId = journal.UserId,
            JournalId = journal.Id,
            ContentPlain = "Other user content"
        };
        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.SaveChangesAsync();

        var response = await Client.PostAsync($"/api/journal-items/{journalItem.Id}/user-patterns", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, await DbContext.UserPatternQuotaUsages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_JournalItemContentIsEmpty()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Empty Content Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "   ");

        var response = await Client.PostAsync($"/api/journal-items/{journalItem.Id}/user-patterns", content: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
        Assert.Equal(0, await DbContext.UserPatternQuotaUsages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task Create_Should_ReturnForbidden_When_FreeTierUserReachedDailyUserPatternLimit()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Quota Limited Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns again tonight. [FORCE_PATTERN_VALID]");

        await TestDataSeeder.AddUserPatternQuotaUsageAsync(DbContext);
        await TestDataSeeder.AddUserPatternQuotaUsageAsync(DbContext);
        await TestDataSeeder.AddUserPatternQuotaUsageAsync(DbContext);

        var response = await Client.PostAsync($"/api/journal-items/{journalItem.Id}/user-patterns", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Quota Exceeded", problem?.Title);
        Assert.Equal(StatusCodes.Status403Forbidden, problem?.Status);
        Assert.Equal("QUOTA_EXCEEDED", GetExtensionValue(problem!, "error"));
        Assert.Contains("user pattern generations", problem!.Detail ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(3, await DbContext.UserPatternQuotaUsages.AsNoTracking().CountAsync());
        Assert.Equal(0, await DbContext.UserPatterns.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task Create_Should_AllowRequest_When_UserHasPro_AndDailyLimitReached()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Pro Quota Journal");
        await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns every morning");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns again tonight. [FORCE_PATTERN_VALID]");

        await TestDataSeeder.AddUserPatternQuotaUsageAsync(DbContext);
        await TestDataSeeder.AddUserPatternQuotaUsageAsync(DbContext);
        await TestDataSeeder.AddUserPatternQuotaUsageAsync(DbContext);
        await TestDataSeeder.GrantProFeatureAsync(DbContext);

        var response = await Client.PostAsync($"/api/journal-items/{journalItem.Id}/user-patterns", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, await response.Content.ReadFromJsonAsync<int>());
        Assert.Equal(4, await DbContext.UserPatternQuotaUsages.AsNoTracking().CountAsync());
        Assert.Equal(1, await DbContext.UserPatterns.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task Create_Should_BeIdempotent_ForExistingPatternKey()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Idempotent Pattern Journal");
        await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns every morning");
        var currentJournalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns again tonight. [FORCE_PATTERN_VALID]");

        var firstResponse = await Client.PostAsync($"/api/journal-items/{currentJournalItem.Id}/user-patterns", content: null);
        var secondResponse = await Client.PostAsync($"/api/journal-items/{currentJournalItem.Id}/user-patterns", content: null);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        Assert.Equal(1, await firstResponse.Content.ReadFromJsonAsync<int>());
        Assert.Equal(1, await secondResponse.Content.ReadFromJsonAsync<int>());
        Assert.Equal(1, await DbContext.UserPatterns.AsNoTracking().CountAsync());
        Assert.Equal(2, await DbContext.UserPatternEvidence.AsNoTracking().CountAsync());
        Assert.Equal(2, await DbContext.UserPatternQuotaUsages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task Create_Should_UseOlderNonWhitespaceEntries_When_MostRecentEntriesAreWhitespaceOnly()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Whitespace Filtering Journal");
        await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns every morning");

        for (var i = 0; i < 7; i++)
        {
            await TestDataSeeder.AddJournalItemAsync(
                DbContext,
                journal.Id,
                contentPlain: "   ");
        }

        var currentJournalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns again tonight. [FORCE_PATTERN_VALID]");

        var response = await Client.PostAsync($"/api/journal-items/{currentJournalItem.Id}/user-patterns", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, await response.Content.ReadFromJsonAsync<int>());
        Assert.Equal(1, await DbContext.UserPatterns.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task Create_Should_ReturnPersistedPatternCount_When_CandidatesCollapseToSamePatternKey()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Duplicate Key Journal");
        await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns every morning");
        var currentJournalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns again tonight. [FORCE_PATTERN_DUPLICATE_KEYS]");

        var response = await Client.PostAsync($"/api/journal-items/{currentJournalItem.Id}/user-patterns", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, await response.Content.ReadFromJsonAsync<int>());
        Assert.Equal(1, await DbContext.UserPatterns.AsNoTracking().CountAsync());
        Assert.Equal(2, await DbContext.UserPatternEvidence.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task Create_Should_NotDuplicateCurrentJournalItem_InPrompt()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Prompt Shape Journal");
        await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "Previous entry about repeated workload pressure.");
        var currentJournalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "Current entry about repeated workload pressure. [FORCE_PATTERN_VALID]");

        string? capturedPrompt = null;
        FakeChatClient.OnExtractionPromptBuilt = prompt => capturedPrompt = prompt;

        try
        {
            var response = await Client.PostAsync($"/api/journal-items/{currentJournalItem.Id}/user-patterns", content: null);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        finally
        {
            FakeChatClient.OnExtractionPromptBuilt = null;
        }

        Assert.NotNull(capturedPrompt);
        Assert.Contains($"Current Journal Item Id: {currentJournalItem.Id}", capturedPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain($"- Journal Item Id: {currentJournalItem.Id}", capturedPrompt, StringComparison.Ordinal);
    }

    private static string? GetExtensionValue(ProblemDetails problemDetails, string key)
    {
        if (!problemDetails.Extensions.TryGetValue(key, out var value) || value is null)
        {
            return null;
        }

        if (value is JsonElement element)
        {
            return element.ValueKind == JsonValueKind.String ? element.GetString() : element.ToString();
        }

        return value.ToString();
    }
}
