using FluentAssertions;
using JAM.Application.Commands.JournalItems.Update;
using JAM.Domain.Entities;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.JournalItems;
public class UpdateJournalItemTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Update_Should_UpdateJournalItem_When_CommandIsValid()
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

        var journalItem = new JournalItem
        {
            JournalId = journal.Id,
            Content = Faker.Lorem.Paragraph(),
            Mood = 5,
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.SaveChangesAsync();

        var command = new UpdateJournalItemCommand(
            Id: journalItem.Id,
            Content: Faker.Lorem.Paragraph(),
            Mood: 7,
            TagIds: [tags[0].Id, tags[1].Id]
        );

        var response = await Client.PutAsJsonAsync("/api/journal-item", command);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var updatedJournalItem = await DbContext.JournalItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == journalItem.Id);
        updatedJournalItem.Should().NotBeNull();
        updatedJournalItem?.Content.Should().Be(command.Content);
    }

    [Fact]
    public async Task Update_Should_ReturnNotFound_When_JournalItemDoesNotExist()
    {
        var command = new UpdateJournalItemCommand(
            Id: 99999,
            Content: Faker.Lorem.Paragraph(),
            Mood: 5,
            TagIds: []
        );

        var response = await Client.PutAsJsonAsync("/api/journal-item", command);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Not Found");
    }

    [Fact]
    public async Task Update_Should_ReturnBadRequest_When_ContentIsEmpty()
    {
        var journal = new Journal { Name = Faker.Lorem.Sentence(3), UserId = Guid.Parse(TestConstants.TestUserId) };
        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItem = new JournalItem
        {
            JournalId = journal.Id,
            Content = Faker.Lorem.Paragraph(),
            Mood = 5,
            UserId = Guid.Parse(TestConstants.TestUserId)
        };
        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.SaveChangesAsync();

        var command = new UpdateJournalItemCommand(
            Id: journalItem.Id,
            Content: string.Empty,
            Mood: 5,
            TagIds: []
        );

        var response = await Client.PutAsJsonAsync("/api/journal-item", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Update_Should_ReturnBadRequest_When_NonExistingTagsProvided()
    {
        var journal = new Journal { Name = Faker.Lorem.Sentence(3), UserId = Guid.Parse(TestConstants.TestUserId) };
        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItem = new JournalItem
        {
            JournalId = journal.Id,
            Content = Faker.Lorem.Paragraph(),
            Mood = 5,
            UserId = Guid.Parse(TestConstants.TestUserId)
        };
        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.SaveChangesAsync();

        var command = new UpdateJournalItemCommand(
            Id: journalItem.Id,
            Content: Faker.Lorem.Paragraph(),
            Mood: 5,
            TagIds: [999, 1000, 1001]
        );

        var response = await Client.PutAsJsonAsync("/api/journal-item", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Update_Should_ReturnBadRequest_When_MoodOutOfRange()
    {
        var journal = new Journal { Name = Faker.Lorem.Sentence(3), UserId = Guid.Parse(TestConstants.TestUserId) };
        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItem = new JournalItem
        {
            JournalId = journal.Id,
            Content = Faker.Lorem.Paragraph(),
            Mood = 5,
            UserId = Guid.Parse(TestConstants.TestUserId)
        };
        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.SaveChangesAsync();

        var command = new UpdateJournalItemCommand(
            Id: journalItem.Id,
            Content: Faker.Lorem.Paragraph(),
            Mood: 15,
            TagIds: []
        );

        var response = await Client.PutAsJsonAsync("/api/journal-item", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
