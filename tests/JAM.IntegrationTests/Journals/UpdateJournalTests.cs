using JAM.Application.Journals.Update;
using JAM.Domain.Journals;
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

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedId = await response.Content.ReadFromJsonAsync<int>();
        Assert.Equal(journal.Id, updatedId);

        var updatedJournal = await DbContext.Journals.AsNoTracking().FirstOrDefaultAsync(x => x.Id == journal.Id);
        Assert.NotNull(updatedJournal);
        Assert.Equal(command.Name, updatedJournal?.Name);
    }

    [Fact]
    public async Task Update_Should_ReturnNotFound_When_JournalDoesNotExist()
    {
        var command = new UpdateJournalCommand(int.MaxValue, Faker.Lorem.Sentence(5), string.Empty, "#FFFFFF", false);

        var response = await Client.PutAsJsonAsync("/api/journals", command);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails?.Status);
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

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
        Assert.True(problemDetails?.Extensions.ContainsKey("errors"));
    }
}
