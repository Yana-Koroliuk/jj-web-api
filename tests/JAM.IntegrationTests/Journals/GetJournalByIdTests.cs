using Bogus;
using FluentAssertions;
using JAM.Application.DTOs;
using JAM.Domain.Journals;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Journals;

public class GetJournalByIdTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetById_Should_ReturnJournal_When_JournalExists()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/journals/{journal.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var journalDto = await response.Content.ReadFromJsonAsync<JournalDto>();
        journalDto.Should().NotBeNull();
        journalDto?.Id.Should().Be(journal.Id);
        journalDto?.Name.Should().Be(journal.Name);
    }

    [Fact]
    public async Task GetById_Should_ReturnNotFound_When_JournalDoesNotExist()
    {
        var journalId = int.MaxValue;

        var response = await Client.GetAsync($"/api/journals/{journalId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Not Found");
        problemDetails?.Status.Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task GetById_Should_ReturnNotFound_When_JournalNotOwnedByUser()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Empty
        };

        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/journals/{journal.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Not Found");
        problemDetails?.Status.Should().Be(StatusCodes.Status404NotFound);
    }
}
