using FluentAssertions;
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
            Insights = "[Placeholder Insights]"
        };

        await DbContext.AiAnalyses.AddAsync(aiAnalysis);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/ai-analyses/{aiAnalysis.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var aiAnalysisDto = await response.Content.ReadFromJsonAsync<AiAnalysisDto>();
        aiAnalysisDto.Should().NotBeNull();
        aiAnalysisDto?.Id.Should().Be(aiAnalysis.Id);
        aiAnalysisDto?.JournalItemId.Should().Be(aiAnalysis.JournalItemId);
        aiAnalysisDto?.AiPersonaId.Should().Be(aiAnalysis.AiPersonaId);
        aiAnalysisDto?.Insights.Should().Be(aiAnalysis.Insights);
    }

    [Fact]
    public async Task GetById_Should_ReturnNotFound_When_AiAnalysisDoesNotExist()
    {
        var aiAnalysisId = int.MaxValue;

        var response = await Client.GetAsync($"/api/ai-analyses/{aiAnalysisId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Not Found");
        problemDetails?.Status.Should().Be(StatusCodes.Status404NotFound);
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
            Insights = "[Placeholder Insights]"
        };

        await DbContext.AiAnalyses.AddAsync(aiAnalysis);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/ai-analyses/{aiAnalysis.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Not Found");
        problemDetails?.Status.Should().Be(StatusCodes.Status404NotFound);
    }
}
