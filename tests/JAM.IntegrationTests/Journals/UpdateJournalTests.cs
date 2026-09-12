using FluentAssertions;
using JAM.Application.Journals.Update;
using JAM.Domain.Entities;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Journals;

public class UpdateJournalTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Update_Should_UpdateJournal_When_CommandIsValid()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var command = new UpdateJournalCommand(journal.Id, Faker.Lorem.Sentence(5), string.Empty, "#FFFFFF", false);

        var response = await Client.PutAsJsonAsync("/api/journals", command);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var updatedJournal = await DbContext.Journals.AsNoTracking().FirstOrDefaultAsync(x => x.Id == journal.Id);
        updatedJournal.Should().NotBeNull();
        updatedJournal?.Name.Should().Be(command.Name);
    }

    [Fact]
    public async Task Update_Should_ReturnNotFound_When_JournalDoesNotExist()
    {
        var command = new UpdateJournalCommand(int.MaxValue, Faker.Lorem.Sentence(5), string.Empty, "#FFFFFF", false);

        var response = await Client.PutAsJsonAsync("/api/journals", command);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Not Found");
        problemDetails?.Status.Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task Update_Should_ReturnBadRequest_When_NameIsEmpty()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var command = new UpdateJournalCommand(journal.Id, string.Empty, string.Empty, "#FFFFFF", false);

        var response = await Client.PutAsJsonAsync("/api/journals", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Validation Error");
        problemDetails?.Status.Should().Be(StatusCodes.Status400BadRequest);
        problemDetails?.Extensions.Should().ContainKey("errors");
    }
}
