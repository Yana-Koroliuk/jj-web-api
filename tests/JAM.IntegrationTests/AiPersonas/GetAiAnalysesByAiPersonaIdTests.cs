using JAM.Application.DTOs;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.AiPersonas;

public class GetAiAnalysesByAiPersonaIdTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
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
}
