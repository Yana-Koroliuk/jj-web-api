using FluentAssertions;
using JAM.Domain.Journals;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Journals;

public class DeleteJournalTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Delete_Should_RemoveJournal_When_JournalExists()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var response = await Client.DeleteAsync($"/api/journals/{journal.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var deletedJournal = await DbContext.Journals.AsNoTracking().FirstOrDefaultAsync(j => j.Id == journal.Id);
        deletedJournal.Should().BeNull();
    }

    [Fact]
    public async Task Delete_Should_ReturnNotFound_When_JournalDoesNotExist()
    {
        var journalId = int.MaxValue;

        var response = await Client.DeleteAsync($"/api/journals/{journalId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Not Found");
        problemDetails?.Status.Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task Delete_Should_ReturnNotFound_When_JournalNotOwnedByUser()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Empty
        };

        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var response = await Client.DeleteAsync($"/api/journals/{journal.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Not Found");
        problemDetails?.Status.Should().Be(StatusCodes.Status404NotFound);
    }
}
