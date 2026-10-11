using JAM.Domain.JournalItems;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.JournalItems;

public class UpdateJournalItemContentTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task UpdateContent_Should_UpdateOnlyContent_When_RequestIsValid()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var tag = await TestDataSeeder.AddTagAsync(DbContext, name: "tag1");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "old plain", contentJson: "{\"old\":true}", mood: 2);

        journalItem.Tags = [tag];
        await DbContext.SaveChangesAsync();

        var request = new
        {
            id = journalItem.Id,
            contentPlain = "new plain",
            contentJson = "{\"new\":true}"
        };

        var response = await Client.PutAsJsonAsync("/api/journal-items/content", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updatedId = await response.Content.ReadFromJsonAsync<int>();
        Assert.Equal(journalItem.Id, updatedId);

        var updated = await DbContext.JournalItems
            .AsNoTracking()
            .Include(x => x.Tags)
            .SingleAsync(x => x.Id == journalItem.Id);

        Assert.Equal("new plain", updated.ContentPlain);
        Assert.Equal("{\"new\":true}", updated.ContentJson);
        Assert.Equal(2, updated.Mood);
        Assert.Single(updated.Tags);
        Assert.Equal(tag.Id, updated.Tags.Single().Id);
    }

    [Fact]
    public async Task UpdateContent_Should_ReturnNotFound_When_JournalItemDoesNotExist()
    {
        var request = new
        {
            id = 99999,
            contentPlain = "new plain",
            contentJson = "{\"new\":true}"
        };

        var response = await Client.PutAsJsonAsync("/api/journal-items/content", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
    }

    [Fact]
    public async Task UpdateContent_Should_ReturnBadRequest_When_ContentPlainExceedsLimit()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "old plain", contentJson: "{\"old\":true}", mood: 2);

        var request = new
        {
            id = journalItem.Id,
            contentPlain = new string('a', 5001),
            contentJson = "{\"new\":true}"
        };

        var response = await Client.PutAsJsonAsync("/api/journal-items/content", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var unchanged = await DbContext.JournalItems.AsNoTracking().SingleAsync(x => x.Id == journalItem.Id);
        Assert.Equal("old plain", unchanged.ContentPlain);
        Assert.Equal("{\"old\":true}", unchanged.ContentJson);
        Assert.Equal(2, unchanged.Mood);
    }
}
