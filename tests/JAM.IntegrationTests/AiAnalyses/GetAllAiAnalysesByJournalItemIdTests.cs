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

public class GetAllAiAnalysesByJournalItemIdTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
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
            new() { JournalItemId = journalItems[0].Id, AiPersonaId = aiPersonas[0].Id, UserId = journal.UserId, Insights = "[Placeholder Insights 1]" },
            new() { JournalItemId = journalItems[0].Id, AiPersonaId = aiPersonas[1].Id, UserId = journal.UserId, Insights = "[Placeholder Insights 2]" },
            new() { JournalItemId = journalItems[1].Id, AiPersonaId = aiPersonas[0].Id, UserId = journal.UserId, Insights = "[Placeholder Insights 3]" }
        };

        await DbContext.AiAnalyses.AddRangeAsync(aiAnalyses);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/journal-items/{journalItems[0].Id}/ai-analyses");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var aiAnalysisDtos = await response.Content.ReadFromJsonAsync<List<AiAnalysisDto>>();
        aiAnalysisDtos.Should().NotBeNull();
        aiAnalysisDtos.Should().HaveCount(aiAnalyses.Where(a => a.JournalItemId == journalItems[0].Id).Count());
        aiAnalysisDtos.Should().OnlyContain(a => a.JournalItemId == journalItems[0].Id);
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

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var aiAnalysisDtos = await response.Content.ReadFromJsonAsync<List<AiAnalysisDto>>();
        aiAnalysisDtos.Should().NotBeNull();
        aiAnalysisDtos.Should().BeEmpty();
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
            new() { JournalItemId = journalItems[0].Id, AiPersonaId = aiPersonas[0].Id, UserId = journal.UserId, Insights = "[User Insights 1]" },
            new() { JournalItemId = journalItems[0].Id, AiPersonaId = aiPersonas[0].Id, UserId = journal.UserId, Insights = "[User Insights 2]" }
        };

        var otherUserAiAnalyses = new List<AiAnalysis>
        {
            new() { JournalItemId = journalItems[0].Id, AiPersonaId = aiPersonas[1].Id, UserId = Guid.Empty, Insights = "[Other User Insights]" }
        };

        await DbContext.AiAnalyses.AddRangeAsync(userAiAnalyses);
        await DbContext.AiAnalyses.AddRangeAsync(otherUserAiAnalyses);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/journal-items/{journalItems[0].Id}/ai-analyses");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var aiAnalysisDtos = await response.Content.ReadFromJsonAsync<List<AiAnalysisDto>>();
        aiAnalysisDtos.Should().NotBeNull();
        aiAnalysisDtos.Should().HaveCount(userAiAnalyses.Count);
        aiAnalysisDtos.Should().OnlyContain(a => a.JournalItemId == journalItems[0].Id);
    }
}
