using JAM.Application.DTOs;
using JAM.Domain.AiAnalyses;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.AiPersonas;

public class GetAiAnalysesByAiPersonaIdTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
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
    public async Task GetAiAnalyses_Should_ReturnAiAnalyses_When_AiPersonaExists()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext);
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id);
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Analyst");

        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, "A");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, "B");

        var response = await Client.GetAsync($"/api/ai-personas/{aiPersona.Id}/ai-analyses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var analyses = await response.Content.ReadFromJsonAsync<List<AiAnalysisDto>>();
        Assert.NotNull(analyses);
        Assert.Equal(2, analyses.Count);
        Assert.All(analyses, x => Assert.Equal(aiPersona.Id, x.AiPersonaId));
        Assert.All(analyses, x => Assert.Equal(AiAnalysisResultStatus.Ready.ToString(), x.ResultStatus));
    }

    [Fact]
    public async Task GetAiAnalyses_Should_ReturnNotFound_When_AiPersonaDoesNotExist()
    {
        var response = await Client.GetAsync("/api/ai-personas/999999/ai-analyses");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Not Found", problem.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
    }

    [Fact]
    public async Task GetAiAnalyses_Should_ReturnServerError_When_ResultJsonIsMalformed()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext);
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id);
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Analyst");

        await DbContext.AiAnalyses.AddAsync(new AiAnalysis
        {
            JournalItemId = journalItem.Id,
            AiPersonaId = aiPersona.Id,
            UserId = TestDataSeeder.TestUserGuid,
            ResultStatus = AiAnalysisResultStatus.Ready,
            Snapshot = "Snapshot",
            ResultJson = InvalidPersistedResultJson
        });
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/ai-personas/{aiPersona.Id}/ai-analyses");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Server Error", problem!.Title);
        Assert.Equal(StatusCodes.Status500InternalServerError, problem.Status);
    }
}
