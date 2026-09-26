using FluentAssertions;
using JAM.Application.DTOs;
using JAM.Domain.AiAnalyses;
using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;
using JAM.Domain.Journals;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.AiAnalyses;

public class GetAllAiAnalysesTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetAll_Should_ReturnAiAnalyses_When_AiAnalysesExist()
    {
        var journals = new List<Journal>
        {
            new() { Name = Faker.Lorem.Sentence(3), UserId = Guid.Parse(TestConstants.TestUserId) },
            new() { Name = Faker.Lorem.Sentence(3), UserId = Guid.Parse(TestConstants.TestUserId) }
        };

        await DbContext.Journals.AddRangeAsync(journals);
        await DbContext.SaveChangesAsync();

        var journalItems = new List<JournalItem>
        {
            new() { ContentPlain = Faker.Lorem.Paragraph(), JournalId = journals[0].Id },
            new() { ContentPlain = Faker.Lorem.Paragraph(), JournalId = journals[1].Id }
        };

        var aiPersonas = new List<AiPersona>
        {
            new() { Name = "Test Persona 1", Description = "Description 1", Characteristics = "Analytical", UserId = Guid.Parse(TestConstants.TestUserId),
            AvatarSource = "icon:Bot" },
            new() { Name = "Test Persona 2", Description = "Description 2", Characteristics = "Creative", UserId = Guid.Parse(TestConstants.TestUserId),
            AvatarSource = "icon:Bot" }
        };

        await DbContext.JournalItems.AddRangeAsync(journalItems);
        await DbContext.AiPersonas.AddRangeAsync(aiPersonas);
        await DbContext.SaveChangesAsync();

        var aiAnalyses = new List<AiAnalysis>
        {
            new() { JournalItemId = journalItems[0].Id, AiPersonaId = aiPersonas[0].Id, UserId = Guid.Parse(TestConstants.TestUserId), Insights = "[Placeholder Insights 1]" },
            new() { JournalItemId = journalItems[1].Id, AiPersonaId = aiPersonas[0].Id, UserId = Guid.Parse(TestConstants.TestUserId), Insights = "[Placeholder Insights 2]" },
            new() { JournalItemId = journalItems[1].Id, AiPersonaId = aiPersonas[1].Id, UserId = Guid.Parse(TestConstants.TestUserId), Insights = "[Placeholder Insights 3]" }
        };

        await DbContext.AiAnalyses.AddRangeAsync(aiAnalyses);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync("/api/ai-analyses");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var aiAnalysisDtos = await response.Content.ReadFromJsonAsync<List<AiAnalysisDto>>();
        aiAnalysisDtos.Should().NotBeNull();
        aiAnalysisDtos.Should().HaveCount(aiAnalyses.Count);
    }

    [Fact]
    public async Task GetAll_Should_ReturnEmptyList_When_NoAiAnalysesExist()
    {
        var response = await Client.GetAsync("/api/ai-analyses");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var aiAnalysisDtos = await response.Content.ReadFromJsonAsync<List<AiAnalysisDto>>();
        aiAnalysisDtos.Should().NotBeNull();
        aiAnalysisDtos.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAll_Should_ReturnOnlyAiAnalysesOwnedByUser()
    {
        var journals = new List<Journal>
        {
            new() { Name = Faker.Lorem.Sentence(3), UserId = Guid.Parse(TestConstants.TestUserId) },
            new() { Name = Faker.Lorem.Sentence(3), UserId = Guid.Empty }
        };

        await DbContext.Journals.AddRangeAsync(journals);
        await DbContext.SaveChangesAsync();

        var journalItems = new List<JournalItem>
        {
            new() { ContentPlain = Faker.Lorem.Paragraph(), JournalId = journals[0].Id },
            new() { ContentPlain = Faker.Lorem.Paragraph(), JournalId = journals[1].Id }
        };

        var aiPersonas = new List<AiPersona>
        {
            new() { Name = "Test Persona 1", Description = "Description 1", Characteristics = "Analytical", UserId = Guid.Parse(TestConstants.TestUserId),
            AvatarSource = "icon:Bot" },
            new() { Name = "Test Persona 2", Description = "Description 2", Characteristics = "Creative", UserId = Guid.Empty,
            AvatarSource = "icon:Bot" }
        };

        await DbContext.JournalItems.AddRangeAsync(journalItems);
        await DbContext.AiPersonas.AddRangeAsync(aiPersonas);
        await DbContext.SaveChangesAsync();

        var userAiAnalyses = new List<AiAnalysis>
        {
            new() { JournalItemId = journalItems[0].Id, AiPersonaId = aiPersonas[0].Id, UserId = Guid.Parse(TestConstants.TestUserId), Insights = "[User Insights 1]" },
            new() { JournalItemId = journalItems[0].Id, AiPersonaId = aiPersonas[0].Id, UserId = Guid.Parse(TestConstants.TestUserId), Insights = "[User Insights 2]" }
        };

        var otherUserAiAnalyses = new List<AiAnalysis>
        {
            new() { JournalItemId = journalItems[1].Id, AiPersonaId = aiPersonas[1].Id, UserId = Guid.Empty, Insights = "[Other User Insights]" }
        };

        await DbContext.AiAnalyses.AddRangeAsync(userAiAnalyses);
        await DbContext.AiAnalyses.AddRangeAsync(otherUserAiAnalyses);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync("/api/ai-analyses");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var aiAnalysisDtos = await response.Content.ReadFromJsonAsync<List<AiAnalysisDto>>();
        aiAnalysisDtos.Should().NotBeNull();
        aiAnalysisDtos.Should().HaveCount(userAiAnalyses.Count);
    }
}
