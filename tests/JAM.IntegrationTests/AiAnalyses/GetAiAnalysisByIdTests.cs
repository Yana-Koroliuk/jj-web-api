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
using System.Text.Json;

namespace JAM.IntegrationTests.AiAnalyses;

public class GetAiAnalysisByIdTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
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

    [Fact]
    public async Task GetById_Should_ReturnAiAnalysis_When_AiAnalysisExists()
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
            UserId = journal.UserId,
            ResultStatus = AiAnalysisResultStatus.Ready,
            ResultJson = StructuredResultJson
        };

        await DbContext.AiAnalyses.AddAsync(aiAnalysis);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/ai-analyses/{aiAnalysis.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var aiAnalysisDto = await response.Content.ReadFromJsonAsync<AiAnalysisDto>();
        Assert.NotNull(aiAnalysisDto);
        Assert.Equal(aiAnalysis.Id, aiAnalysisDto?.Id);
        Assert.Equal(aiAnalysis.JournalItemId, aiAnalysisDto?.JournalItemId);
        Assert.Equal(aiAnalysis.AiPersonaId, aiAnalysisDto?.AiPersonaId);
        Assert.NotNull(aiAnalysisDto?.Result);
        Assert.Equal(AiAnalysisResultStatus.Ready.ToString(), aiAnalysisDto?.ResultStatus);

        using var content = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(content.RootElement.GetProperty("result").TryGetProperty("meta", out _));
    }

    [Fact]
    public async Task GetById_Should_ReturnNotFound_When_AiAnalysisDoesNotExist()
    {
        var aiAnalysisId = int.MaxValue;

        var response = await Client.GetAsync($"/api/ai-analyses/{aiAnalysisId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails?.Status);
    }

    [Fact]
    public async Task GetById_Should_ReturnNotFound_When_AiAnalysisNotOwnedByUser()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Empty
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
            ResultJson = StructuredResultJson
        };

        await DbContext.AiAnalyses.AddAsync(aiAnalysis);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/ai-analyses/{aiAnalysis.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails?.Status);
    }

    [Fact]
    public async Task GetById_Should_ReturnServerError_When_ResultJsonIsMalformed()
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
            UserId = journal.UserId,
            ResultStatus = AiAnalysisResultStatus.Ready,
            ResultJson = InvalidPersistedResultJson
        };

        await DbContext.AiAnalyses.AddAsync(aiAnalysis);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/ai-analyses/{aiAnalysis.Id}");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Server Error", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status500InternalServerError, problemDetails.Status);
    }
}
