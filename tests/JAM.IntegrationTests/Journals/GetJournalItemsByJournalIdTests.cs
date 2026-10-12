using JAM.Application.DTOs;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Journals;

public class GetJournalItemsByJournalIdTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetJournalItems_Should_ReturnJournalItems_When_JournalExists()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Main");
        await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "First");
        await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Second");

        var otherJournal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Other");
        await TestDataSeeder.AddJournalItemAsync(DbContext, otherJournal.Id, contentPlain: "Other item");

        var response = await Client.GetAsync($"/api/journals/{journal.Id}/journal-items");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = await response.Content.ReadFromJsonAsync<List<JournalItemDto>>();
        Assert.NotNull(items);
        Assert.Equal(2, items.Count);
        Assert.All(items, x => Assert.Equal(journal.Id, x.JournalId));
    }

    [Fact]
    public async Task GetJournalItems_Should_ReturnNotFound_When_JournalDoesNotExist()
    {
        var response = await Client.GetAsync("/api/journals/999999/journal-items");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Not Found", problem.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
    }
}
