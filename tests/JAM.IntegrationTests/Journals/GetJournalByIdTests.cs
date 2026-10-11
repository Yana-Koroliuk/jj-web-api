using Bogus;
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

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var journalDto = await response.Content.ReadFromJsonAsync<JournalDto>();
        Assert.NotNull(journalDto);
        Assert.Equal(journal.Id, journalDto?.Id);
        Assert.Equal(journal.Name, journalDto?.Name);
    }

    [Fact]
    public async Task GetById_Should_ReturnNotFound_When_JournalDoesNotExist()
    {
        var journalId = int.MaxValue;

        var response = await Client.GetAsync($"/api/journals/{journalId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails?.Status);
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

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails?.Status);
    }
}
