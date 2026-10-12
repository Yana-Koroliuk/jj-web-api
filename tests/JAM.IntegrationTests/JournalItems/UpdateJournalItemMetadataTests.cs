using JAM.Domain.JournalItems;
using JAM.Domain.Tags;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.JournalItems;

public class UpdateJournalItemMetadataTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task UpdateMetadata_Should_UpdateMoodAndTags_When_RequestIsValid()
    {
        var (journalItem, _, tag2) = await SeedJournalItemWithTagsAsync();

        var response = await Client.PutAsJsonAsync("/api/journal-items/metadata", new
        {
            id = journalItem.Id,
            mood = 5,
            tagIds = new[] { tag2.Id }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await DbContext.JournalItems
            .AsNoTracking()
            .Include(x => x.Tags)
            .SingleAsync(x => x.Id == journalItem.Id);

        Assert.Equal("seed plain", updated.ContentPlain);
        Assert.Equal("seed json", updated.ContentJson);
        Assert.Equal(5, updated.Mood);
        Assert.Single(updated.Tags);
        Assert.Equal(tag2.Id, updated.Tags.Single().Id);
    }

    [Fact]
    public async Task UpdateMetadata_Should_ClearMood_When_MoodIsNull()
    {
        var (journalItem, tag1, tag2) = await SeedJournalItemWithTagsAsync();

        var response = await Client.PutAsJsonAsync("/api/journal-items/metadata", new
        {
            id = journalItem.Id,
            mood = (int?)null,
            tagIds = new[] { tag1.Id, tag2.Id }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await DbContext.JournalItems
            .AsNoTracking()
            .Include(x => x.Tags)
            .SingleAsync(x => x.Id == journalItem.Id);

        Assert.Null(updated.Mood);
        Assert.Equal([tag1.Id, tag2.Id], updated.Tags.Select(x => x.Id).OrderBy(x => x));
    }

    [Fact]
    public async Task UpdateMetadata_Should_ClearTags_When_TagIdsIsEmpty()
    {
        var (journalItem, _, _) = await SeedJournalItemWithTagsAsync();

        var response = await Client.PutAsJsonAsync("/api/journal-items/metadata", new
        {
            id = journalItem.Id,
            mood = 2,
            tagIds = Array.Empty<int>()
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await DbContext.JournalItems
            .AsNoTracking()
            .Include(x => x.Tags)
            .SingleAsync(x => x.Id == journalItem.Id);

        Assert.Equal(2, updated.Mood);
        Assert.Empty(updated.Tags);
    }

    [Fact]
    public async Task UpdateMetadata_Should_ReturnBadRequest_When_TagIdsMissing()
    {
        var (journalItem, _, _) = await SeedJournalItemWithTagsAsync();

        var response = await Client.PutAsJsonAsync("/api/journal-items/metadata", new
        {
            id = journalItem.Id,
            mood = 5
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateMetadata_Should_ClearMood_When_MoodIsOmitted()
    {
        var (journalItem, _, _) = await SeedJournalItemWithTagsAsync();

        var response = await Client.PutAsJsonAsync("/api/journal-items/metadata", new
        {
            id = journalItem.Id,
            tagIds = Array.Empty<int>()
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await DbContext.JournalItems
            .AsNoTracking()
            .Include(x => x.Tags)
            .SingleAsync(x => x.Id == journalItem.Id);

        Assert.Null(updated.Mood);
        Assert.Empty(updated.Tags);
    }

    [Fact]
    public async Task UpdateMetadata_Should_ReturnBadRequest_When_MoodOutOfRange()
    {
        var (journalItem, _, _) = await SeedJournalItemWithTagsAsync();

        var response = await Client.PutAsJsonAsync("/api/journal-items/metadata", new
        {
            id = journalItem.Id,
            mood = 15,
            tagIds = Array.Empty<int>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateMetadata_Should_ReturnBadRequest_When_TagIdsContainsUnknownIds()
    {
        var (journalItem, _, _) = await SeedJournalItemWithTagsAsync();

        var response = await Client.PutAsJsonAsync("/api/journal-items/metadata", new
        {
            id = journalItem.Id,
            mood = 3,
            tagIds = new[] { 99999 }
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateMetadata_Should_ReturnBadRequest_When_TagIdsIsNull()
    {
        var (journalItem, _, _) = await SeedJournalItemWithTagsAsync();

        var response = await Client.PutAsJsonAsync("/api/journal-items/metadata", new
        {
            id = journalItem.Id,
            mood = 3,
            tagIds = (int[]?)null
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateMetadata_Should_ReturnNotFound_When_JournalItemDoesNotExist()
    {
        var response = await Client.PutAsJsonAsync("/api/journal-items/metadata", new
        {
            id = 99999,
            mood = 4,
            tagIds = Array.Empty<int>()
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
    }

    private async Task<(JournalItem JournalItem, Tag Tag1, Tag Tag2)> SeedJournalItemWithTagsAsync()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Journal");
        var tag1 = await TestDataSeeder.AddTagAsync(DbContext, name: "tag1");
        var tag2 = await TestDataSeeder.AddTagAsync(DbContext, name: "tag2");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "seed plain",
            contentJson: "seed json",
            mood: 2);

        journalItem.Tags = [tag1, tag2];
        await DbContext.SaveChangesAsync();

        return (journalItem, tag1, tag2);
    }
}
