using JAM.Application.DTOs;
using JAM.IntegrationTests.Abstractions;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.JournalItems;

public class GetJournalItemsWithFiltersTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetAll_Should_ReturnAllJournalItemsOrderedByCreatedOnDesc_When_NoFiltersProvided()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Main");
        await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "First");
        await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Second");
        await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Third");

        var response = await Client.GetAsync("/api/journal-items");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = await ReadItemsAsync(response);
        Assert.Equal(3, items.Count);
        Assert.True(IsSortedByCreatedOnDesc(items));
    }

    [Fact]
    public async Task GetAll_Should_FilterByJournalId_When_JournalIdProvided()
    {
        var journal1 = await TestDataSeeder.AddJournalAsync(DbContext, name: "Primary");
        var journal2 = await TestDataSeeder.AddJournalAsync(DbContext, name: "Secondary");
        await TestDataSeeder.AddJournalItemAsync(DbContext, journal1.Id, contentPlain: "Item 1");
        await TestDataSeeder.AddJournalItemAsync(DbContext, journal1.Id, contentPlain: "Item 2");
        await TestDataSeeder.AddJournalItemAsync(DbContext, journal2.Id, contentPlain: "Item 3");

        var response = await Client.GetAsync($"/api/journal-items?journalId={journal1.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = await ReadItemsAsync(response);
        Assert.Equal(2, items.Count);
        Assert.All(items, x => Assert.Equal(journal1.Id, x.JournalId));
    }

    [Fact]
    public async Task GetAll_Should_FilterByTagIdsUsingOr_When_MultipleTagIdsProvided()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Main");
        var tagA = await TestDataSeeder.AddTagAsync(DbContext, name: "focus");
        var tagB = await TestDataSeeder.AddTagAsync(DbContext, name: "work");
        var tagC = await TestDataSeeder.AddTagAsync(DbContext, name: "life");

        var item1 = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Item A");
        var item2 = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Item B");
        var item3 = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Item C");

        item1.Tags = [tagA];
        item2.Tags = [tagB];
        item3.Tags = [tagC];
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/journal-items?tagIds={tagA.Id}&tagIds={tagB.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = await ReadItemsAsync(response);
        var ids = items.Select(x => x.Id).OrderBy(x => x).ToArray();
        Assert.Equal([item1.Id, item2.Id], ids);
    }

    [Fact]
    public async Task GetAll_Should_FilterByMoodsUsingOr_When_MultipleMoodsProvided()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Main");
        var item1 = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Mood 1", mood: 1);
        var item2 = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Mood 4", mood: 4);
        await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "No mood", mood: null);

        var response = await Client.GetAsync("/api/journal-items?moods=1&moods=4");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = await ReadItemsAsync(response);
        var ids = items.Select(x => x.Id).OrderBy(x => x).ToArray();
        Assert.Equal([item1.Id, item2.Id], ids);
    }

    [Fact]
    public async Task GetAll_Should_FilterByQueryAgainstContent_When_QueryProvided()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Main");
        var matchingItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "Went hiking in the mountains");
        await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Read a book");

        var response = await Client.GetAsync("/api/journal-items?query=hiking");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = await ReadItemsAsync(response);
        Assert.Single(items);
        Assert.Equal(matchingItem.Id, items[0].Id);
    }

    [Fact]
    public async Task GetAll_Should_FilterByQueryAgainstTagName_When_QueryProvided()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Main");
        var focusTag = await TestDataSeeder.AddTagAsync(DbContext, name: "FocusFlow");
        var otherTag = await TestDataSeeder.AddTagAsync(DbContext, name: "Reading");

        var matchingItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Plain text");
        var nonMatchingItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Another plain text");

        matchingItem.Tags = [focusTag];
        nonMatchingItem.Tags = [otherTag];
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync("/api/journal-items?query=focus");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = await ReadItemsAsync(response);
        Assert.Single(items);
        Assert.Equal(matchingItem.Id, items[0].Id);
    }

    [Fact]
    public async Task GetAll_Should_FilterByQueryAgainstJournalName_When_QueryProvided()
    {
        var travelJournal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Travel Notes");
        var workJournal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Work Log");

        var matchingItem = await TestDataSeeder.AddJournalItemAsync(DbContext, travelJournal.Id, contentPlain: "Plain entry");
        await TestDataSeeder.AddJournalItemAsync(DbContext, workJournal.Id, contentPlain: "Another entry");

        var response = await Client.GetAsync("/api/journal-items?query=travel");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = await ReadItemsAsync(response);
        Assert.Single(items);
        Assert.Equal(matchingItem.Id, items[0].Id);
    }

    [Fact]
    public async Task GetAll_Should_ApplyAllFiltersWithAnd_When_CombinedFiltersProvided()
    {
        var journal1 = await TestDataSeeder.AddJournalAsync(DbContext, name: "Main");
        var journal2 = await TestDataSeeder.AddJournalAsync(DbContext, name: "Other");
        var targetTag = await TestDataSeeder.AddTagAsync(DbContext, name: "focus");
        var otherTag = await TestDataSeeder.AddTagAsync(DbContext, name: "other");

        var matchingItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal1.Id, contentPlain: "alpha entry", mood: 1);
        var wrongTagItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal1.Id, contentPlain: "alpha entry", mood: 1);
        var wrongMoodItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal1.Id, contentPlain: "alpha entry", mood: 2);
        var wrongJournalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal2.Id, contentPlain: "alpha entry", mood: 1);

        matchingItem.Tags = [targetTag];
        wrongTagItem.Tags = [otherTag];
        wrongMoodItem.Tags = [targetTag];
        wrongJournalItem.Tags = [targetTag];
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync($"/api/journal-items?journalId={journal1.Id}&moods=1&tagIds={targetTag.Id}&query=alpha");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = await ReadItemsAsync(response);
        Assert.Single(items);
        Assert.Equal(matchingItem.Id, items[0].Id);
    }

    [Fact]
    public async Task GetAll_Should_ReturnBadRequest_When_MoodIsOutOfRange()
    {
        var response = await Client.GetAsync("/api/journal-items?moods=9");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_Should_ReturnBadRequest_When_TagIdIsInvalid()
    {
        var response = await Client.GetAsync("/api/journal-items?tagIds=-1");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<List<JournalItemDto>> ReadItemsAsync(HttpResponseMessage response)
    {
        var items = await response.Content.ReadFromJsonAsync<List<JournalItemDto>>();
        Assert.NotNull(items);
        return items;
    }

    private static bool IsSortedByCreatedOnDesc(IReadOnlyList<JournalItemDto> items)
    {
        for (var i = 1; i < items.Count; i++)
        {
            if (items[i - 1].CreatedOn < items[i].CreatedOn)
            {
                return false;
            }
        }

        return true;
    }
}
