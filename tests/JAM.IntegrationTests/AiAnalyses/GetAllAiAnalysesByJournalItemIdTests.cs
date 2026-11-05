using JAM.Application.DTOs;
using JAM.Domain.AiAnalyses;
using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;
using JAM.Domain.Journals;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.AiAnalyses;

public class GetAllAiAnalysesByJournalItemIdTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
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

    [Fact]
    public async Task GetAllByJournalItemId_Should_ReturnAnalyses_When_AiAnalysesExist()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItems = new List<JournalItem>
        {
            new() { ContentPlain = Faker.Lorem.Paragraph(), ContentJson = Faker.Lorem.Paragraph(), UserId = journal.UserId, JournalId = journal.Id },
            new() { ContentPlain = Faker.Lorem.Paragraph(), ContentJson = Faker.Lorem.Paragraph(), UserId = journal.UserId, JournalId = journal.Id }
        };

        var aiPersonas = new List<AiPersona>
        {
            new() { Name = "Test Persona 1", Description = "Description 1", Characteristics = "Analytical", UserId = journal.UserId,
            AvatarSource = "icon:Bot" },
            new() { Name = "Test Persona 2", Description = "Description 2", Characteristics = "Creative", UserId = journal.UserId,
            AvatarSource = "icon:Bot" }
        };

        await DbContext.JournalItems.AddRangeAsync(journalItems);
        await DbContext.AiPersonas.AddRangeAsync(aiPersonas);
        await DbContext.SaveChangesAsync();

        var aiAnalyses = new List<AiAnalysis>
        {
            new() { JournalItemId = journalItems[0].Id, AiPersonaId = aiPersonas[0].Id, UserId = journal.UserId, ResultStatus = AiAnalysisResultStatus.Ready, ResultJson = BuildResultJson("Placeholder Insights 1") },
            new() { JournalItemId = journalItems[0].Id, AiPersonaId = aiPersonas[1].Id, UserId = journal.UserId, ResultStatus = AiAnalysisResultStatus.Ready, ResultJson = BuildResultJson("Placeholder Insights 2") },
            new() { JournalItemId = journalItems[1].Id, AiPersonaId = aiPersonas[0].Id, UserId = journal.UserId, ResultStatus = AiAnalysisResultStatus.Ready, ResultJson = BuildResultJson("Placeholder Insights 3") }
        };

        await DbContext.AiAnalyses.AddRangeAsync(aiAnalyses);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/journal-items/{journalItems[0].Id}/ai-analyses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var aiAnalysisDtos = await response.Content.ReadFromJsonAsync<List<AiAnalysisDto>>();
        Assert.NotNull(aiAnalysisDtos);
        Assert.Equal(aiAnalyses.Where(a => a.JournalItemId == journalItems[0].Id).Count(), aiAnalysisDtos.Count);
        Assert.All(aiAnalysisDtos, a => Assert.Equal(journalItems[0].Id, a.JournalItemId));
        Assert.All(aiAnalysisDtos, analysis =>
        {
            Assert.NotNull(analysis.Result);
            Assert.True(analysis.Result.Insights.Count >= 2);
            Assert.Equal(AiAnalysisResultStatus.Ready.ToString(), analysis.ResultStatus);
        });
    }

    [Fact]
    public async Task GetAllByJournalItemId_Should_ReturnEmptyList_When_NoAiAnalysesExist()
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
            ContentJson = Faker.Lorem.Paragraph(),
            JournalId = journal.Id,
            UserId = journal.UserId
        };

        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/journal-items/{journalItem.Id}/ai-analyses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var aiAnalysisDtos = await response.Content.ReadFromJsonAsync<List<AiAnalysisDto>>();
        Assert.NotNull(aiAnalysisDtos);
        Assert.Empty(aiAnalysisDtos);
    }

    [Fact]
    public async Task GetAllByJournalItemId_Should_ReturnOnlyAiAnalysesOwnedByUser()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItems = new List<JournalItem>
        {
            new() { ContentPlain = Faker.Lorem.Paragraph(), ContentJson = Faker.Lorem.Paragraph(), UserId = journal.UserId, JournalId = journal.Id },
            new() { ContentPlain = Faker.Lorem.Paragraph(), ContentJson = Faker.Lorem.Paragraph(), UserId = journal.UserId, JournalId = journal.Id }
        };

        var aiPersonas = new List<AiPersona>
        {
            new() { Name = "Test Persona 1", Description = "Description 1", Characteristics = "Analytical", UserId = journal.UserId,
            AvatarSource = "icon:Bot" },
            new() { Name = "Test Persona 2", Description = "Description 2", Characteristics = "Creative", UserId = Guid.Empty,
            AvatarSource = "icon:Bot" }
        };

        await DbContext.JournalItems.AddRangeAsync(journalItems);
        await DbContext.AiPersonas.AddRangeAsync(aiPersonas);
        await DbContext.SaveChangesAsync();

        var userAiAnalyses = new List<AiAnalysis>
        {
            new() { JournalItemId = journalItems[0].Id, AiPersonaId = aiPersonas[0].Id, UserId = journal.UserId, ResultStatus = AiAnalysisResultStatus.Ready, ResultJson = BuildResultJson("User Insights 1") },
            new() { JournalItemId = journalItems[0].Id, AiPersonaId = aiPersonas[0].Id, UserId = journal.UserId, ResultStatus = AiAnalysisResultStatus.Ready, ResultJson = BuildResultJson("User Insights 2") }
        };

        var otherUserAiAnalyses = new List<AiAnalysis>
        {
            new() { JournalItemId = journalItems[0].Id, AiPersonaId = aiPersonas[1].Id, UserId = Guid.Empty, ResultStatus = AiAnalysisResultStatus.Ready, ResultJson = BuildResultJson("Other User Insights") }
        };

        await DbContext.AiAnalyses.AddRangeAsync(userAiAnalyses);
        await DbContext.AiAnalyses.AddRangeAsync(otherUserAiAnalyses);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/journal-items/{journalItems[0].Id}/ai-analyses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var aiAnalysisDtos = await response.Content.ReadFromJsonAsync<List<AiAnalysisDto>>();
        Assert.NotNull(aiAnalysisDtos);
        Assert.Equal(userAiAnalyses.Count, aiAnalysisDtos.Count);
        Assert.All(aiAnalysisDtos, a => Assert.Equal(journalItems[0].Id, a.JournalItemId));
        Assert.All(aiAnalysisDtos, analysis =>
        {
            Assert.NotNull(analysis.Result);
            Assert.True(analysis.Result.Insights.Count >= 2);
            Assert.Equal(AiAnalysisResultStatus.Ready.ToString(), analysis.ResultStatus);
        });
    }

    [Fact]
    public async Task GetAllByJournalItemId_Should_ReturnServerError_When_ResultJsonIsMalformed()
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
            ContentJson = Faker.Lorem.Paragraph(),
            UserId = journal.UserId,
            JournalId = journal.Id
        };

        var aiPersona = new AiPersona
        {
            Name = "Test Persona",
            Description = "Description 1",
            Characteristics = "Analytical",
            UserId = journal.UserId,
            AvatarSource = "icon:Bot"
        };

        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.AiPersonas.AddAsync(aiPersona);
        await DbContext.SaveChangesAsync();

        await DbContext.AiAnalyses.AddAsync(new AiAnalysis
        {
            JournalItemId = journalItem.Id,
            AiPersonaId = aiPersona.Id,
            UserId = journal.UserId,
            ResultStatus = AiAnalysisResultStatus.Ready,
            ResultJson = InvalidPersistedResultJson
        });
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/journal-items/{journalItem.Id}/ai-analyses");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Server Error", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status500InternalServerError, problemDetails.Status);
    }

    private static string BuildResultJson(string summary)
    {
        return $$"""
            {
              "opening": "Opening",
              "summary": "{{summary}}",
              "insights": [
                { "title": "Insight 1", "body": "Body 1", "emoji": "💡", "evidenceFromText": "Evidence 1" },
                { "title": "Insight 2", "body": "Body 2", "emoji": "🧠", "evidenceFromText": null }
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
    }

}
