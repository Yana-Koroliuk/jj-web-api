using JAM.Application.DTOs;
using JAM.Domain.Abstractions;
using JAM.Domain.ActionItems;
using JAM.Domain.AiAnalyses;
using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;
using JAM.Domain.Journals;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.ActionItems;

public class ActionItemsControllerTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetActionItems_Should_ReturnCurrentUserItemsSortedNewestFirst()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry", contentJson: "{}");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mentor", description: "desc");
        var aiAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id);

        var older = await TestDataSeeder.AddActionItemAsync(DbContext, journalItem.Id, aiAnalysis.Id, 0, "Older");
        var newer = await TestDataSeeder.AddActionItemAsync(DbContext, journalItem.Id, aiAnalysis.Id, 1, "Newer");

        older.CreatedOn = new DateTimeOffset(2025, 1, 1, 8, 0, 0, TimeSpan.Zero);
        newer.CreatedOn = new DateTimeOffset(2025, 1, 2, 8, 0, 0, TimeSpan.Zero);

        await DbContext.ActionItems.AddAsync(new ActionItem
        {
            UserId = Guid.Empty,
            JournalItemId = journalItem.Id,
            AiAnalysisId = aiAnalysis.Id,
            RecommendationIndex = 2,
            Content = "Other user item",
            IsCompleted = false
        });

        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync("/api/action-items");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<List<ActionItemDto>>();
        Assert.NotNull(result);
        Assert.Equal(2, result!.Count);
        Assert.Equal(newer.Id, result[0].Id);
        Assert.Equal(older.Id, result[1].Id);
        Assert.Equal(EntityStatus.Active.ToString(), result[0].Status);
        Assert.Equal(EntityStatus.Active.ToString(), result[1].Status);
    }

    [Fact]
    public async Task GetActionItems_Should_ApplyOptionalFilters()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var firstJournalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry 1", contentJson: "{}");
        var secondJournalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry 2", contentJson: "{}");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mentor", description: "desc");
        var firstAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, firstJournalItem.Id, aiPersona.Id);
        var secondAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, secondJournalItem.Id, aiPersona.Id, insights: "Different");

        var expected = await TestDataSeeder.AddActionItemAsync(
            DbContext,
            firstJournalItem.Id,
            firstAnalysis.Id,
            0,
            "Match",
            isCompleted: true);

        await TestDataSeeder.AddActionItemAsync(
            DbContext,
            firstJournalItem.Id,
            firstAnalysis.Id,
            1,
            "Wrong completion",
            isCompleted: false);

        await TestDataSeeder.AddActionItemAsync(
            DbContext,
            secondJournalItem.Id,
            secondAnalysis.Id,
            0,
            "Wrong journal item",
            isCompleted: true);

        var response = await Client.GetAsync($"/api/action-items?isCompleted=true&journalItemId={firstJournalItem.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<List<ActionItemDto>>();
        Assert.NotNull(result);
        Assert.Single(result!);
        Assert.Equal(expected.Id, result[0].Id);
    }

    [Fact]
    public async Task GetActionItemById_Should_ReturnNotFound_When_ItemIsNotOwnedByCurrentUser()
    {
        var actionItem = await SeedActionItemForOtherUserAsync();

        var response = await Client.GetAsync($"/api/action-items/{actionItem.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails.Status);
    }

    [Fact]
    public async Task GetActionItemById_Should_ReturnOwnedItem()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry", contentJson: "{}");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mentor", description: "desc");
        var aiAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id);
        var actionItem = await TestDataSeeder.AddActionItemAsync(DbContext, journalItem.Id, aiAnalysis.Id, 0, "Owned item");

        var response = await Client.GetAsync($"/api/action-items/{actionItem.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ActionItemDto>();
        Assert.NotNull(result);
        Assert.Equal(actionItem.Id, result!.Id);
        Assert.Equal(journalItem.Id, result.JournalItemId);
        Assert.Equal(EntityStatus.Active.ToString(), result.Status);
    }

    [Fact]
    public async Task PatchActionItemCompletion_Should_UpdateCompletionState_When_OwnedByCurrentUser()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry", contentJson: "{}");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mentor", description: "desc");
        var aiAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id);
        var actionItem = await TestDataSeeder.AddActionItemAsync(DbContext, journalItem.Id, aiAnalysis.Id, 0, "Do thing", isCompleted: false);

        var response = await Client.PatchAsJsonAsync($"/api/action-items/{actionItem.Id}/completion", new { isCompleted = true });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<int>();
        Assert.Equal(actionItem.Id, result);

        var persisted = await DbContext.ActionItems.AsNoTracking().SingleAsync(x => x.Id == actionItem.Id);
        Assert.True(persisted.IsCompleted);
    }

    [Fact]
    public async Task UpdateActionItem_Should_UpdateContent_When_OwnedByCurrentUser()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry", contentJson: "{}");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mentor", description: "desc");
        var aiAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id);
        var actionItem = await TestDataSeeder.AddActionItemAsync(
            DbContext,
            journalItem.Id,
            aiAnalysis.Id,
            0,
            "Initial content",
            isCompleted: false);

        var response = await Client.PutAsJsonAsync(
            "/api/action-items",
            new { id = actionItem.Id, content = "Updated content", isCompleted = true });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<int>();
        Assert.Equal(actionItem.Id, result);

        var persisted = await DbContext.ActionItems.AsNoTracking().SingleAsync(x => x.Id == actionItem.Id);
        Assert.Equal("Updated content", persisted.Content);
        Assert.True(persisted.IsCompleted);
    }

    [Fact]
    public async Task UpdateActionItem_Should_ReturnNotFound_When_ItemIsNotOwnedByCurrentUser()
    {
        var actionItem = await SeedActionItemForOtherUserAsync();

        var response = await Client.PutAsJsonAsync(
            "/api/action-items",
            new { id = actionItem.Id, content = "Updated content", isCompleted = true });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails.Status);
    }

    [Fact]
    public async Task PatchActionItemCompletion_Should_ReturnNotFound_When_ItemIsNotOwnedByCurrentUser()
    {
        var actionItem = await SeedActionItemForOtherUserAsync();

        var response = await Client.PatchAsJsonAsync($"/api/action-items/{actionItem.Id}/completion", new { isCompleted = true });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails.Status);
    }

    [Fact]
    public async Task DeleteActionItem_Should_DeleteOwnedItem()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry", contentJson: "{}");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mentor", description: "desc");
        var aiAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id);
        var actionItem = await TestDataSeeder.AddActionItemAsync(DbContext, journalItem.Id, aiAnalysis.Id, 0, "Delete me");

        var response = await Client.DeleteAsync($"/api/action-items/{actionItem.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var exists = await DbContext.ActionItems.AsNoTracking().AnyAsync(x => x.Id == actionItem.Id);
        Assert.False(exists);
    }

    [Fact]
    public async Task DeleteActionItem_Should_ReturnNotFound_When_ItemIsNotOwnedByCurrentUser()
    {
        var actionItem = await SeedActionItemForOtherUserAsync();

        var response = await Client.DeleteAsync($"/api/action-items/{actionItem.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails.Status);
    }

    [Fact]
    public async Task ArchiveActionItem_Should_SetStatusArchived_When_OwnedByCurrentUser()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry", contentJson: "{}");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mentor", description: "desc");
        var aiAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id);
        var actionItem = await TestDataSeeder.AddActionItemAsync(DbContext, journalItem.Id, aiAnalysis.Id, 0, "Archive me");

        var response = await Client.PutAsync($"/api/action-items/{actionItem.Id}/archive", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<int>();
        Assert.Equal(actionItem.Id, result);

        var persisted = await DbContext.ActionItems.AsNoTracking().SingleAsync(x => x.Id == actionItem.Id);
        Assert.Equal(EntityStatus.Archived, persisted.Status);
    }

    [Fact]
    public async Task ArchiveActionItem_Should_ReturnNotFound_When_ItemIsNotOwnedByCurrentUser()
    {
        var actionItem = await SeedActionItemForOtherUserAsync();

        var response = await Client.PutAsync($"/api/action-items/{actionItem.Id}/archive", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails.Status);
    }

    [Fact]
    public async Task RestoreActionItem_Should_SetStatusActive_When_OwnedByCurrentUser()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry", contentJson: "{}");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mentor", description: "desc");
        var aiAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id);
        var actionItem = await TestDataSeeder.AddActionItemAsync(
            DbContext,
            journalItem.Id,
            aiAnalysis.Id,
            0,
            "Restore me",
            status: EntityStatus.Archived);

        var response = await Client.PutAsync($"/api/action-items/{actionItem.Id}/restore", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<int>();
        Assert.Equal(actionItem.Id, result);

        var persisted = await DbContext.ActionItems.AsNoTracking().SingleAsync(x => x.Id == actionItem.Id);
        Assert.Equal(EntityStatus.Active, persisted.Status);
    }

    [Fact]
    public async Task RestoreActionItem_Should_ReturnNotFound_When_ItemIsNotOwnedByCurrentUser()
    {
        var actionItem = await SeedActionItemForOtherUserAsync();

        var response = await Client.PutAsync($"/api/action-items/{actionItem.Id}/restore", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails.Status);
    }

    private async Task<ActionItem> SeedActionItemForOtherUserAsync()
    {
        var journal = new Journal
        {
            Name = "Other user journal",
            UserId = Guid.Empty
        };

        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItem = new JournalItem
        {
            JournalId = journal.Id,
            UserId = Guid.Empty,
            ContentPlain = "Entry",
            ContentJson = "{}"
        };

        var aiPersona = new AiPersona
        {
            Name = "Other persona",
            Description = "desc",
            UserId = Guid.Empty,
            AvatarSource = "icon:Bot"
        };

        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.AiPersonas.AddAsync(aiPersona);
        await DbContext.SaveChangesAsync();

        var aiAnalysis = new AiAnalysis
        {
            JournalItemId = journalItem.Id,
            AiPersonaId = aiPersona.Id,
            UserId = Guid.Empty,
            ResultStatus = AiAnalysisResultStatus.Ready,
            Snapshot = "Snapshot",
            ResultJson = """
                {
                  "opening": "Opening",
                  "summary": "Summary",
                  "insights": [],
                  "recommendations": [
                    { "task": "Write one clear next step", "why": "A named next step makes the analysis actionable." },
                    { "task": "Schedule ten minutes to start it", "why": "A short time block makes the action easier to begin." }
                  ],
                  "closing": "Closing",
                  "quote": null,
                  "mood": "neutral"
                }
                """
        };

        await DbContext.AiAnalyses.AddAsync(aiAnalysis);
        await DbContext.SaveChangesAsync();

        var actionItem = new ActionItem
        {
            UserId = Guid.Empty,
            JournalItemId = journalItem.Id,
            AiAnalysisId = aiAnalysis.Id,
            RecommendationIndex = 0,
            Content = "Other user item",
            IsCompleted = false
        };

        await DbContext.ActionItems.AddAsync(actionItem);
        await DbContext.SaveChangesAsync();

        return actionItem;
    }
}
