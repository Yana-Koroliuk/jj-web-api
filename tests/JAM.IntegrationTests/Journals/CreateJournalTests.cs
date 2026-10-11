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

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var journalId = await response.Content.ReadFromJsonAsync<int>();
        Assert.True(journalId > 0);

        var createdJournal = await DbContext.Journals.AsNoTracking().FirstOrDefaultAsync(x => x.Id == journalId);
        Assert.NotNull(createdJournal);
        Assert.Equal(command.Name, createdJournal?.Name);
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_NameIsEmpty()
    {
        var command = new CreateJournalCommand(string.Empty, string.Empty, "#FFFFFF");

        var response = await Client.PostAsJsonAsync("/api/journals", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
        Assert.True(problemDetails?.Extensions.ContainsKey("errors"));
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_NameExceedsMaxLength()
    {
        var command = new CreateJournalCommand(Faker.Lorem.Sentence(101), string.Empty, "#FFFFFF");

        var response = await Client.PostAsJsonAsync("/api/journals", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
        Assert.True(problemDetails?.Extensions.ContainsKey("errors"));
    }
}
