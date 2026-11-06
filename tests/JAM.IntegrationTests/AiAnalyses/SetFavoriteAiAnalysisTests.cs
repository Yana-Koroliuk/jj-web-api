using JAM.Application.DTOs;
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

namespace JAM.IntegrationTests.AiAnalyses;

public class SetFavoriteAiAnalysisTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    private const string InvalidPersistedResultJson = """
        {
          "opening": "Opening",
          "summary": "Summary",
          "insights": [],
          "closing": "Closing",
          "quote": null,
          "mood": "neutral"
        }
        """;

    private const string StructuredResultJson = """
        {
          "opening": "Opening",
          "summary": "Summary",
          "insights": [
            { "title": "Insight 1", "body": "Body 1", "emoji": "💡", "evidenceFromText": "Evidence 1" }
          ],
          "recommendations": [
            { "task": "Write one clear next step", "why": "A named next step makes the analysis actionable." },
            { "task": "Schedule ten minutes to start it", "why": "A short time block makes the action easier to begin." }
          ],
          "closing": "Closing",
          "quote": null,
          "mood": "reflective"
        }
        """;

    private const string LimitedResultJson = """
        {
          "opening": "",
          "summary": "",
          "insights": [],
          "recommendations": [],
          "closing": "",
          "quote": null,
          "mood": "neutral"
        }
        """;

    [Fact]
    public async Task SetFavorite_Should_ClearSiblingFavorites_AndMarkSelectedAnalysis()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Set Favorite Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var originalFavorite = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "favorite", isFavorite: true);
        var selectedAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "selected");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "other");

        var response = await Client.PutAsync($"/api/ai-analyses/{selectedAnalysis.Id}/favorite", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var resultId = await response.Content.ReadFromJsonAsync<int>();
        Assert.Equal(selectedAnalysis.Id, resultId);

        var analyses = await DbContext.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == journalItem.Id)
            .ToListAsync();

        var favoriteAnalyses = analyses.Where(x => x.IsFavorite).ToList();
        Assert.Single(favoriteAnalyses);
        Assert.Equal(selectedAnalysis.Id, favoriteAnalyses[0].Id);
        Assert.Contains(analyses, x => x.Id == originalFavorite.Id && !x.IsFavorite);
    }

    [Fact]
    public async Task SetFavorite_Should_SwitchToOlderAnalysis_When_SelectedAnalysisHasLowerId()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Set Older Favorite Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var selectedAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "older");
        var currentFavorite = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "newer", isFavorite: true);

        var response = await Client.PutAsync($"/api/ai-analyses/{selectedAnalysis.Id}/favorite", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var analyses = await DbContext.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == journalItem.Id)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.Equal(2, analyses.Count);
        Assert.True(analyses[0].IsFavorite);
        Assert.False(analyses[1].IsFavorite);
        Assert.Equal(selectedAnalysis.Id, analyses[0].Id);
        Assert.Equal(currentFavorite.Id, analyses[1].Id);
    }

    [Fact]
    public async Task SetFavorite_Should_ReturnBadRequest_When_SelectedAnalysisIsNotReady()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Set Limited Favorite Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var currentFavorite = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "favorite", isFavorite: true);
        var limitedAnalysis = new AiAnalysis
        {
            JournalItemId = journalItem.Id,
            AiPersonaId = aiPersona.Id,
            UserId = TestDataSeeder.TestUserGuid,
            ResultStatus = AiAnalysisResultStatus.Fallback,
            Snapshot = "Snapshot",
            ResultJson = LimitedResultJson
        };

        await DbContext.AiAnalyses.AddAsync(limitedAnalysis);
        await DbContext.SaveChangesAsync();

        var response = await Client.PutAsync($"/api/ai-analyses/{limitedAnalysis.Id}/favorite", content: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Bad Request", problemDetails.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails.Status);

        var analyses = await DbContext.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == journalItem.Id)
            .ToListAsync();

        var favoriteAnalyses = analyses.Where(x => x.IsFavorite).ToList();
        Assert.Equal(2, analyses.Count);
        Assert.Single(favoriteAnalyses);
        Assert.Equal(currentFavorite.Id, favoriteAnalyses[0].Id);
        Assert.Contains(analyses, x => x.Id == limitedAnalysis.Id && !x.IsFavorite);
    }

    [Fact]
    public async Task SetFavorite_Should_ReturnBadRequest_When_SelectedAnalysisPayloadIsMalformed()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Set Malformed Favorite Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var currentFavorite = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "favorite", isFavorite: true);
        var malformedAnalysis = new AiAnalysis
        {
            JournalItemId = journalItem.Id,
            AiPersonaId = aiPersona.Id,
            UserId = TestDataSeeder.TestUserGuid,
            ResultStatus = AiAnalysisResultStatus.Ready,
            Snapshot = "Snapshot",
            ResultJson = InvalidPersistedResultJson
        };

        await DbContext.AiAnalyses.AddAsync(malformedAnalysis);
        await DbContext.SaveChangesAsync();

        var response = await Client.PutAsync($"/api/ai-analyses/{malformedAnalysis.Id}/favorite", content: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Bad Request", problemDetails.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails.Status);

        var analyses = await DbContext.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == journalItem.Id)
            .ToListAsync();

        var favoriteAnalyses = analyses.Where(x => x.IsFavorite).ToList();
        Assert.Equal(2, analyses.Count);
        Assert.Single(favoriteAnalyses);
        Assert.Equal(currentFavorite.Id, favoriteAnalyses[0].Id);
        Assert.Contains(analyses, x => x.Id == malformedAnalysis.Id && !x.IsFavorite);
    }

    [Fact]
    public async Task SetFavorite_Should_ReturnNotFound_When_AiAnalysisDoesNotExist()
    {
        var response = await Client.PutAsync($"/api/ai-analyses/{int.MaxValue}/favorite", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails.Status);
    }

    [Fact]
    public async Task SetFavorite_Should_ReturnNotFound_When_AiAnalysisIsNotOwnedByUser()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItem = new JournalItem
        {
            ContentPlain = Faker.Lorem.Paragraph(),
            ContentJson = "{}",
            JournalId = journal.Id,
            UserId = journal.UserId
        };

        var aiPersona = new AiPersona
        {
            Name = "Test Persona",
            Description = "Description for Test Persona",
            Characteristics = "Analytical, Creative",
            UserId = journal.UserId,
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
            ResultJson = StructuredResultJson,
            Snapshot = "Snapshot"
        };

        await DbContext.AiAnalyses.AddAsync(aiAnalysis);
        await DbContext.SaveChangesAsync();

        var response = await Client.PutAsync($"/api/ai-analyses/{aiAnalysis.Id}/favorite", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails.Status);
    }

    [Fact]
    public async Task GetAllByJournalItemId_Should_ExposeUpdatedFavoriteFlags_After_SetFavorite()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Favorite Readback Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var newestAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "newest", isFavorite: true);
        newestAnalysis.CreatedOn = DateTimeOffset.UtcNow.AddMinutes(-1);

        var selectedAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "selected");
        selectedAnalysis.CreatedOn = DateTimeOffset.UtcNow.AddMinutes(-2);

        await DbContext.SaveChangesAsync();

        var setFavoriteResponse = await Client.PutAsync($"/api/ai-analyses/{selectedAnalysis.Id}/favorite", content: null);
        Assert.Equal(HttpStatusCode.OK, setFavoriteResponse.StatusCode);

        var response = await Client.GetAsync($"/api/journal-items/{journalItem.Id}/ai-analyses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var analyses = await response.Content.ReadFromJsonAsync<List<AiAnalysisDto>>();
        Assert.NotNull(analyses);
        Assert.Equal(2, analyses.Count);
        Assert.Equal(newestAnalysis.Id, analyses[0].Id);
        Assert.Equal(selectedAnalysis.Id, analyses[1].Id);
        Assert.False(analyses[0].IsFavorite);
        Assert.True(analyses[1].IsFavorite);
    }
}
