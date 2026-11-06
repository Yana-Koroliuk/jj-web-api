using JAM.Application.DTOs;
using JAM.Domain.Abstractions;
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

public class ConvertRecommendationToActionItemTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task ConvertRecommendation_Should_CreateActionItem_When_RequestIsValid()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry content", contentJson: "{\"type\":\"doc\",\"content\":[{\"type\":\"paragraph\"}]}");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mentor", description: "desc");
        var aiAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id);

        var response = await Client.PostAsync($"/api/ai-analyses/{aiAnalysis.Id}/recommendations/0/action-item", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ActionItemDto>();
        Assert.NotNull(result);
        Assert.Equal(0, result!.RecommendationIndex);
        Assert.Equal(aiAnalysis.Id, result.AiAnalysisId);
        Assert.Equal(journalItem.Id, result.JournalItemId);
        Assert.Equal(EntityStatus.Active.ToString(), result.Status);

        var actionItem = await DbContext.ActionItems.AsNoTracking().SingleOrDefaultAsync(x => x.Id == result.Id);
        Assert.NotNull(actionItem);
        Assert.Equal(journalItem.Id, actionItem!.JournalItemId);
        Assert.Equal(aiAnalysis.Id, actionItem.AiAnalysisId);
        Assert.Equal(0, actionItem.RecommendationIndex);
        Assert.False(actionItem.IsCompleted);
        Assert.Equal(EntityStatus.Active, actionItem.Status);
        Assert.Equal("Write one clear next step", actionItem.Content);
    }

    [Fact]
    public async Task ConvertRecommendation_Should_ReturnConflict_When_RecommendationAlreadyConverted()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry content", contentJson: "{\"type\":\"doc\",\"content\":[{\"type\":\"paragraph\"}]}");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mentor", description: "desc");
        var aiAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id);

        var firstResponse = await Client.PostAsync($"/api/ai-analyses/{aiAnalysis.Id}/recommendations/0/action-item", null);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        var firstResult = await firstResponse.Content.ReadFromJsonAsync<ActionItemDto>();

        var secondResponse = await Client.PostAsync($"/api/ai-analyses/{aiAnalysis.Id}/recommendations/0/action-item", null);

        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);

        var problemDetails = await secondResponse.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(firstResult);
        Assert.NotNull(problemDetails);
        Assert.Equal("Conflict", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status409Conflict, problemDetails.Status);

        var actionItemsCount = await DbContext.ActionItems.CountAsync(x => x.AiAnalysisId == aiAnalysis.Id && x.RecommendationIndex == 0);
        Assert.Equal(1, actionItemsCount);
    }

    [Fact]
    public async Task ConvertRecommendation_Should_ReturnBadRequest_When_IndexIsOutOfRange()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry content", contentJson: "{\"type\":\"doc\",\"content\":[{\"type\":\"paragraph\"}]}");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mentor", description: "desc");
        var aiAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id);

        var response = await Client.PostAsync($"/api/ai-analyses/{aiAnalysis.Id}/recommendations/99/action-item", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Bad Request", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails.Status);

        var actionItemsCount = await DbContext.ActionItems.CountAsync();
        Assert.Equal(0, actionItemsCount);
    }

    [Fact]
    public async Task ConvertRecommendation_Should_ReturnNotFound_When_AiAnalysisDoesNotExist()
    {
        var response = await Client.PostAsync("/api/ai-analyses/999999/recommendations/0/action-item", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails.Status);
    }

    [Fact]
    public async Task ConvertRecommendation_Should_ReturnNotFound_When_AiAnalysisIsNotOwnedByCurrentUser()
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

        var response = await Client.PostAsync($"/api/ai-analyses/{aiAnalysis.Id}/recommendations/0/action-item", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails.Status);
    }

    [Fact]
    public async Task ConvertRecommendation_Should_ReturnServerError_When_RecommendationsAreNull()
    {
        var aiAnalysis = await SeedOwnedAiAnalysisAsync("""
            {
              "opening": "Opening",
              "summary": "Summary",
              "insights": [],
              "recommendations": null,
              "closing": "Closing",
              "quote": null,
              "mood": "neutral"
            }
            """);

        var response = await Client.PostAsync($"/api/ai-analyses/{aiAnalysis.Id}/recommendations/0/action-item", null);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Server Error", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status500InternalServerError, problemDetails.Status);

        var actionItemsCount = await DbContext.ActionItems.CountAsync();
        Assert.Equal(0, actionItemsCount);
    }

    [Fact]
    public async Task ConvertRecommendation_Should_ReturnServerError_When_RecommendationsAreMissing()
    {
        var aiAnalysis = await SeedOwnedAiAnalysisAsync("""
            {
              "opening": "Opening",
              "summary": "Summary",
              "insights": [],
              "closing": "Closing",
              "quote": null,
              "mood": "neutral"
            }
            """);

        var response = await Client.PostAsync($"/api/ai-analyses/{aiAnalysis.Id}/recommendations/0/action-item", null);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Server Error", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status500InternalServerError, problemDetails.Status);

        var actionItemsCount = await DbContext.ActionItems.CountAsync();
        Assert.Equal(0, actionItemsCount);
    }

    [Fact]
    public async Task ConvertRecommendation_Should_ReturnServerError_When_RecommendationItemIsNull()
    {
        var aiAnalysis = await SeedOwnedAiAnalysisAsync("""
            {
              "opening": "Opening",
              "summary": "Summary",
              "insights": [],
              "recommendations": [null],
              "closing": "Closing",
              "quote": null,
              "mood": "neutral"
            }
            """);

        var response = await Client.PostAsync($"/api/ai-analyses/{aiAnalysis.Id}/recommendations/0/action-item", null);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Server Error", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status500InternalServerError, problemDetails.Status);

        var actionItemsCount = await DbContext.ActionItems.CountAsync();
        Assert.Equal(0, actionItemsCount);
    }

    private async Task<AiAnalysis> SeedOwnedAiAnalysisAsync(string resultJson)
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry content", contentJson: "{}");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mentor", description: "desc");

        var aiAnalysis = new AiAnalysis
        {
            JournalItemId = journalItem.Id,
            AiPersonaId = aiPersona.Id,
            UserId = TestDataSeeder.TestUserGuid,
            ResultStatus = AiAnalysisResultStatus.Ready,
            Snapshot = "Snapshot",
            ResultJson = resultJson
        };

        await DbContext.AiAnalyses.AddAsync(aiAnalysis);
        await DbContext.SaveChangesAsync();

        return aiAnalysis;
    }
}
