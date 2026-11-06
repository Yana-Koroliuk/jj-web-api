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
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.ActionItems;

public class GetActionItemsByJournalItemIdTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetActionItems_Should_ReturnOnlyCurrentUserActionItems_ForJournalItem()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry content", contentJson: "{}");
        var otherJournalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Other content", contentJson: "{}");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mentor", description: "desc");
        var aiAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id);
        var otherAiAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, otherJournalItem.Id, aiPersona.Id, insights: "Other");

        var expectedActionItem = await TestDataSeeder.AddActionItemAsync(DbContext, journalItem.Id, aiAnalysis.Id, recommendationIndex: 0, content: "Expected action");

        await TestDataSeeder.AddActionItemAsync(DbContext, otherJournalItem.Id, otherAiAnalysis.Id, recommendationIndex: 0, content: "Different journal item");

        await DbContext.ActionItems.AddAsync(new ActionItem
        {
            UserId = Guid.Empty,
            JournalItemId = journalItem.Id,
            AiAnalysisId = aiAnalysis.Id,
            RecommendationIndex = 1,
            Content = "Other user item",
            IsCompleted = false
        });
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/journal-items/{journalItem.Id}/action-items");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<List<ActionItemDto>>();
        Assert.NotNull(result);
        Assert.Single(result!);

        var actionItem = result[0];
        Assert.Equal(expectedActionItem.Id, actionItem.Id);
        Assert.Equal(journalItem.Id, actionItem.JournalItemId);
        Assert.Equal(aiAnalysis.Id, actionItem.AiAnalysisId);
        Assert.Equal(0, actionItem.RecommendationIndex);
        Assert.Equal(EntityStatus.Active.ToString(), actionItem.Status);
    }

    [Fact]
    public async Task GetActionItems_Should_ReturnNotFound_When_JournalItemDoesNotExist()
    {
        var response = await Client.GetAsync("/api/journal-items/999999/action-items");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails.Status);
    }

    [Fact]
    public async Task GetActionItems_Should_ReturnNotFound_When_JournalItemIsNotOwnedByCurrentUser()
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
            Description = "Other description",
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

        await DbContext.ActionItems.AddAsync(new ActionItem
        {
            UserId = Guid.Empty,
            JournalItemId = journalItem.Id,
            AiAnalysisId = aiAnalysis.Id,
            RecommendationIndex = 0,
            Content = "Other user item",
            IsCompleted = false
        });
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/journal-items/{journalItem.Id}/action-items");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails.Status);
    }

    [Fact]
    public async Task GetActionItems_Should_ReturnEmpty_When_SourceAiAnalysisDeleted()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry content", contentJson: "{}");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mentor", description: "desc");
        var aiAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id);
        var actionItem = await TestDataSeeder.AddActionItemAsync(DbContext, journalItem.Id, aiAnalysis.Id, recommendationIndex: 0, content: "Expected action");

        DbContext.AiAnalyses.Remove(aiAnalysis);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/journal-items/{journalItem.Id}/action-items");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<List<ActionItemDto>>();
        Assert.NotNull(result);
        Assert.NotNull(actionItem);
        Assert.Empty(result!);
    }
}
