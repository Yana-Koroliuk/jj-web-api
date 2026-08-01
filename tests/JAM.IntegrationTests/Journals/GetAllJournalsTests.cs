using FluentAssertions;
using JAM.Application.DTOs;
using JAM.Domain.Entities;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Journals;

public class GetAllJournalsTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetAll_Should_ReturnJournals_When_JournalsExist()
    {
        var journals = new List<Journal>
        {
            new() { Name = Faker.Lorem.Sentence(3), UserId = Guid.Parse(TestConstants.TestUserId) },
            new() { Name = Faker.Lorem.Sentence(4), UserId = Guid.Parse(TestConstants.TestUserId) }
        };

        await DbContext.Journals.AddRangeAsync(journals);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync("/api/journals");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var journalDtos = await response.Content.ReadFromJsonAsync<List<JournalDto>>();
        journalDtos.Should().NotBeNull();
        journalDtos.Should().HaveCount(journals.Count);
    }

    [Fact]
    public async Task GetAll_Should_ReturnEmptyList_When_NoJournalsExist()
    {
        var response = await Client.GetAsync("/api/journals");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var journalDtos = await response.Content.ReadFromJsonAsync<List<JournalDto>>();
        journalDtos.Should().NotBeNull();
        journalDtos.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAll_Should_ReturnOnlyJournalsOwnedByUser()
    {
        var userJournals = new List<Journal>
        {
            new() { Name = Faker.Lorem.Sentence(3), UserId = Guid.Parse(TestConstants.TestUserId) },
            new() { Name = Faker.Lorem.Sentence(4), UserId = Guid.Parse(TestConstants.TestUserId) }
        };

        var otherUserJournals = new List<Journal>
        {
            new() { Name = Faker.Lorem.Sentence(3), UserId = Guid.Empty },
            new() { Name = Faker.Lorem.Sentence(4), UserId = Guid.Empty }
        };

        await DbContext.Journals.AddRangeAsync(userJournals);
        await DbContext.Journals.AddRangeAsync(otherUserJournals);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync("/api/journals");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var journalDtos = await response.Content.ReadFromJsonAsync<List<JournalDto>>();
        journalDtos.Should().NotBeNull();
        journalDtos.Should().HaveCount(userJournals.Count);
    }
}
