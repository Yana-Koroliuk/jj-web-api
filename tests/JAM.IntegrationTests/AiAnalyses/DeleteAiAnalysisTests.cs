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

public class DeleteAiAnalysisTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    private const string StructuredResultJson = """
        {
          "opening": "Opening",
          "summary": "Summary",
          "insights": [
            { "title": "Insight 1", "body": "Body 1", "emoji": "💡", "evidenceFromText": "Evidence 1" },
            { "title": "Insight 2", "body": "Body 2", "emoji": "🧠", "evidenceFromText": null }
          ],
          "recommendations": [
            { "title": "Recommendation 1", "body": "Recommendation body 1" }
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
          "mood": "neutral",
          "meta": {
            "generationStatus": "limited"
          }
        }
        """;

    [Fact]
    public async Task Delete_Should_RemoveAiAnalysis_When_AiAnalysisExists()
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
            JournalId = journal.Id,
        };

        var aiPersona = new AiPersona
        {
            Name = "Test Persona",
            Description = "Description for Test Persona",
            Characteristics = "Analytical, Creative",
            UserId = Guid.Parse(TestConstants.TestUserId),
            AvatarSource = "icon:Bot"
        };

        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.AiPersonas.AddAsync(aiPersona);
        await DbContext.SaveChangesAsync();

        var aiAnalysis = new AiAnalysis
        {
            JournalItemId = journalItem.Id,
            AiPersonaId = aiPersona.Id,
            UserId = journal.UserId,
            ResultJson = StructuredResultJson
        };

        await DbContext.AiAnalyses.AddAsync(aiAnalysis);
        await DbContext.SaveChangesAsync();

        var response = await Client.DeleteAsync($"/api/ai-analyses/{aiAnalysis.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var deletedAnalysis = await DbContext.AiAnalyses.AsNoTracking().FirstOrDefaultAsync(a => a.Id == aiAnalysis.Id);
        Assert.Null(deletedAnalysis);
    }

    [Fact]
    public async Task Delete_Should_ReturnNotFound_When_AiAnalysisDoesNotExist()
    {
        var aiAnalysisId = int.MaxValue;

        var response = await Client.DeleteAsync($"/api/ai-analyses/{aiAnalysisId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails?.Status);
    }

    [Fact]
    public async Task Delete_Should_ReturnNotFound_When_AiAnalysisNotOwnedByUser()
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
            JournalId = journal.Id,
        };

        var aiPersona = new AiPersona
        {
            Name = "Test Persona",
            Description = "Description for Test Persona",
            Characteristics = "Analytical, Creative",
            UserId = Guid.Parse(TestConstants.TestUserId),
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
            ResultJson = StructuredResultJson
        };

        await DbContext.AiAnalyses.AddAsync(aiAnalysis);
        await DbContext.SaveChangesAsync();

        var response = await Client.DeleteAsync($"/api/ai-analyses/{aiAnalysis.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails?.Status);
    }

    [Fact]
    public async Task Delete_Should_DeleteLinkedActionItems_When_AiAnalysisExists()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry content", contentJson: "{}");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mentor", description: "desc");
        var aiAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id);
        var actionItem = await TestDataSeeder.AddActionItemAsync(DbContext, journalItem.Id, aiAnalysis.Id, recommendationIndex: 0, content: "Follow up");

        var response = await Client.DeleteAsync($"/api/ai-analyses/{aiAnalysis.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var deletedAnalysis = await DbContext.AiAnalyses.AsNoTracking().FirstOrDefaultAsync(a => a.Id == aiAnalysis.Id);
        Assert.Null(deletedAnalysis);

        var deletedActionItem = await DbContext.ActionItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == actionItem.Id);
        Assert.Null(deletedActionItem);
    }

    [Fact]
    public async Task Delete_Should_PromoteNewestRemainingAnalysis_When_DeletingFavorite()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Delete Favorite Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var favoriteAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "favorite", isFavorite: true);
        var olderRemaining = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "older");
        var newestRemaining = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "newest");

        favoriteAnalysis.CreatedOn = DateTimeOffset.UtcNow.AddMinutes(-3);
        olderRemaining.CreatedOn = DateTimeOffset.UtcNow.AddMinutes(-2);
        newestRemaining.CreatedOn = DateTimeOffset.UtcNow.AddMinutes(-1);
        await DbContext.SaveChangesAsync();

        var response = await Client.DeleteAsync($"/api/ai-analyses/{favoriteAnalysis.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var analyses = await DbContext.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == journalItem.Id)
            .ToListAsync();

        var favoriteAnalyses = analyses.Where(x => x.IsFavorite).ToList();
        Assert.Equal(2, analyses.Count);
        Assert.Single(favoriteAnalyses);
        Assert.Equal(newestRemaining.Id, favoriteAnalyses[0].Id);
        Assert.Contains(analyses, x => x.Id == olderRemaining.Id && !x.IsFavorite);
    }

    [Fact]
    public async Task Delete_Should_PromoteNewestReadyRemainingAnalysis_When_NewerAnalysisIsNotReady()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Delete Ready Fallback Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var favoriteAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "favorite", isFavorite: true);
        var readyFallback = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "ready fallback");
        var limitedNewest = new AiAnalysis
        {
            JournalItemId = journalItem.Id,
            AiPersonaId = aiPersona.Id,
            UserId = TestDataSeeder.TestUserGuid,
            Snapshot = "Snapshot",
            ResultJson = LimitedResultJson
        };

        await DbContext.AiAnalyses.AddAsync(limitedNewest);
        await DbContext.SaveChangesAsync();

        favoriteAnalysis.CreatedOn = DateTimeOffset.UtcNow.AddMinutes(-3);
        readyFallback.CreatedOn = DateTimeOffset.UtcNow.AddMinutes(-2);
        limitedNewest.CreatedOn = DateTimeOffset.UtcNow.AddMinutes(-1);
        await DbContext.SaveChangesAsync();

        var response = await Client.DeleteAsync($"/api/ai-analyses/{favoriteAnalysis.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var analyses = await DbContext.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == journalItem.Id)
            .ToListAsync();

        var favoriteAnalyses = analyses.Where(x => x.IsFavorite).ToList();
        Assert.Equal(2, analyses.Count);
        Assert.Single(favoriteAnalyses);
        Assert.Equal(readyFallback.Id, favoriteAnalyses[0].Id);
        Assert.Contains(analyses, x => x.Id == limitedNewest.Id && !x.IsFavorite);
    }

    [Fact]
    public async Task Delete_Should_NotChangeFavorite_When_DeletingNonFavorite()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Delete Secondary Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var favoriteAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "favorite", isFavorite: true);
        var removableAnalysis = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "secondary");

        var response = await Client.DeleteAsync($"/api/ai-analyses/{removableAnalysis.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var analyses = await DbContext.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == journalItem.Id)
            .ToListAsync();

        var favoriteAnalyses = analyses.Where(x => x.IsFavorite).ToList();
        Assert.Single(analyses);
        Assert.Single(favoriteAnalyses);
        Assert.Equal(favoriteAnalysis.Id, favoriteAnalyses[0].Id);
    }
}
