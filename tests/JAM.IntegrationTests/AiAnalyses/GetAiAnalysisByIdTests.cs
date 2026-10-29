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

public class GetAiAnalysisByIdTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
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
          "mood": "reflective",
          "meta": {
            "generationStatus": "ready"
          }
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
        Assert.NotNull(aiAnalysisDto?.Result.Meta);
        Assert.Equal(AiAnalysisGenerationStatus.Ready, aiAnalysisDto?.Result.Meta?.GenerationStatus);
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
    public async Task GetById_Should_ReturnUnavailableMeta_When_ResultJsonIsMalformed()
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
            ResultJson = "{ malformed"
        };

        await DbContext.AiAnalyses.AddAsync(aiAnalysis);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/ai-analyses/{aiAnalysis.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var aiAnalysisDto = await response.Content.ReadFromJsonAsync<AiAnalysisDto>();
        Assert.NotNull(aiAnalysisDto);
        Assert.NotNull(aiAnalysisDto?.Result.Meta);
        Assert.Equal(AiAnalysisGenerationStatus.Unavailable, aiAnalysisDto?.Result.Meta?.GenerationStatus);
        AssertEmptyResult(aiAnalysisDto!.Result);
    }

    [Fact]
    public async Task GetById_Should_ReturnUnavailableMeta_When_ResultJsonContainsLegacyStatus()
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
            ResultJson = """
                {
                  "opening": "Legacy payload",
                  "summary": "Legacy payload",
                  "insights": [],
                  "recommendations": [],
                  "closing": "Legacy payload",
                  "quote": null,
                  "mood": "neutral",
                  "meta": {
                    "generationStatus": "full"
                  }
                }
                """
        };

        await DbContext.AiAnalyses.AddAsync(aiAnalysis);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/ai-analyses/{aiAnalysis.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var aiAnalysisDto = await response.Content.ReadFromJsonAsync<AiAnalysisDto>();
        Assert.NotNull(aiAnalysisDto);
        Assert.NotNull(aiAnalysisDto?.Result.Meta);
        Assert.Equal(AiAnalysisGenerationStatus.Unavailable, aiAnalysisDto?.Result.Meta?.GenerationStatus);
        AssertEmptyResult(aiAnalysisDto!.Result);
    }

    [Fact]
    public async Task GetById_Should_ReturnUnavailableMeta_When_ResultJsonIsMissingMeta()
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
            ResultJson = """
                {
                  "opening": "Opening",
                  "summary": "Summary",
                  "insights": [],
                  "recommendations": [
                    { "title": "Recommendation 1", "body": "Recommendation body 1" }
                  ],
                  "closing": "Closing",
                  "quote": null,
                  "mood": "reflective"
                }
                """
        };

        await DbContext.AiAnalyses.AddAsync(aiAnalysis);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/ai-analyses/{aiAnalysis.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var aiAnalysisDto = await response.Content.ReadFromJsonAsync<AiAnalysisDto>();
        Assert.NotNull(aiAnalysisDto);
        Assert.NotNull(aiAnalysisDto?.Result.Meta);
        Assert.Equal(AiAnalysisGenerationStatus.Unavailable, aiAnalysisDto?.Result.Meta?.GenerationStatus);
        AssertEmptyResult(aiAnalysisDto!.Result);
    }

    private static void AssertEmptyResult(AiAnalysisResultDto result)
    {
        Assert.Equal(string.Empty, result.Opening);
        Assert.Equal(string.Empty, result.Summary);
        Assert.Equal(string.Empty, result.Closing);
        Assert.Empty(result.Insights);
        Assert.Empty(result.Recommendations);
        Assert.Null(result.Quote);
        Assert.Equal(AiAnalysisMood.Neutral, result.Mood);
    }
}
