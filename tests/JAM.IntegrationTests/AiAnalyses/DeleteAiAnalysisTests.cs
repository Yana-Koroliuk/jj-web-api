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
}
