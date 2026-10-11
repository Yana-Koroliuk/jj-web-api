using JAM.Application.JournalItems.Create;
using JAM.Domain.Journals;
using JAM.Domain.Tags;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.JournalItems;
public class CreateJournalItemTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Create_Should_CreateJournalItem_When_CommandIsValid()
    {
        var journal = new Journal { Name = Faker.Lorem.Sentence(3), UserId = Guid.Parse(TestConstants.TestUserId) };
        var tags = new List<Tag>
        {
            new() { Name = "tag1", UserId = Guid.Parse(TestConstants.TestUserId) },
            new() { Name = "tag2", UserId = Guid.Parse(TestConstants.TestUserId) }
        };
        await DbContext.Journals.AddAsync(journal);
        await DbContext.Tags.AddRangeAsync(tags);
        await DbContext.SaveChangesAsync();

        var command = new CreateJournalItemCommand(
            JournalId: journal.Id,
            ContentPlain: Faker.Lorem.Paragraph(),
            ContentJson: Faker.Lorem.Paragraph(),
            Mood: 5,
            TagIds: [tags[0].Id, tags[1].Id]
        );

        var response = await Client.PostAsJsonAsync("/api/journal-items", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var journalItemId = await response.Content.ReadFromJsonAsync<int>();
        Assert.True(journalItemId > 0);

        var createdJournalItem = await DbContext.JournalItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == journalItemId);
        Assert.NotNull(createdJournalItem);
        Assert.Equal(command.ContentPlain, createdJournalItem?.ContentPlain);
    }

    [Fact]
    public async Task Create_Should_ReturnNotFound_When_JournalDoesNotExist()
    {
        var command = new CreateJournalItemCommand(
            JournalId: 99999,
            ContentPlain: Faker.Lorem.Paragraph(),
            ContentJson: Faker.Lorem.Paragraph(),
            Mood: 5,
            TagIds: []
        );

        var response = await Client.PostAsJsonAsync("/api/journal-items", command);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_NonExistingTagsProvided()
    {
        var journal = new Journal { Name = Faker.Lorem.Sentence(3), UserId = Guid.Parse(TestConstants.TestUserId) };
        var command = new CreateJournalItemCommand(
            JournalId: journal.Id,
            ContentPlain: Faker.Lorem.Paragraph(),
            ContentJson: Faker.Lorem.Paragraph(),
            Mood: 5,
            TagIds: [999, 1000, 1001]
        );
        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var response = await Client.PostAsJsonAsync("/api/journal-items", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }


    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_MoodOutOfRange()
    {
        var journal = new Journal { Name = Faker.Lorem.Sentence(3), UserId = Guid.Parse(TestConstants.TestUserId) };
        var command = new CreateJournalItemCommand(
            JournalId: journal.Id,
            ContentPlain: Faker.Lorem.Paragraph(),
            ContentJson: Faker.Lorem.Paragraph(),
            Mood: 15,
            TagIds: []
        );
        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var response = await Client.PostAsJsonAsync("/api/journal-items", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

}
