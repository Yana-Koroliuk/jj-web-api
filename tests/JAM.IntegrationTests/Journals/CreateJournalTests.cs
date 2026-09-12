using FluentAssertions;
using JAM.Application.Journals.Create;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Journals;

public class CreateJournalTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Create_Should_CreateJournal_When_CommandIsValid()
    {
        var command = new CreateJournalCommand(Faker.Lorem.Sentence(3), string.Empty, "#FFFFFF");

        var response = await Client.PostAsJsonAsync("/api/journals", command);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var journalId = await response.Content.ReadFromJsonAsync<int>();
        journalId.Should().BePositive();

        var createdJournal = await DbContext.Journals.AsNoTracking().FirstOrDefaultAsync(x => x.Id == journalId);
        createdJournal.Should().NotBeNull();
        createdJournal?.Name.Should().Be(command.Name);
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_NameIsEmpty()
    {
        var command = new CreateJournalCommand(string.Empty, string.Empty, "#FFFFFF");

        var response = await Client.PostAsJsonAsync("/api/journals", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Validation Error");
        problemDetails?.Status.Should().Be(StatusCodes.Status400BadRequest);
        problemDetails?.Extensions.Should().ContainKey("errors");
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_NameExceedsMaxLength()
    {
        var command = new CreateJournalCommand(Faker.Lorem.Sentence(101), string.Empty, "#FFFFFF");

        var response = await Client.PostAsJsonAsync("/api/journals", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Validation Error");
        problemDetails?.Status.Should().Be(StatusCodes.Status400BadRequest);
        problemDetails?.Extensions.Should().ContainKey("errors");
    }
}
