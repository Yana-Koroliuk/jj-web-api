using FluentAssertions;
using JAM.Application.Commands.JournalItems.Create;
using JAM.Domain.Entities;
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
            Content: Faker.Lorem.Paragraph(),
            Mood: 5,
            TagIds: [tags[0].Id, tags[1].Id]
        );

        var response = await Client.PostAsJsonAsync("/api/journal-item", command);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var journalItemId = await response.Content.ReadFromJsonAsync<int>();
        journalItemId.Should().BePositive();

        var createdJournalItem = await DbContext.JournalItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == journalItemId);
        createdJournalItem.Should().NotBeNull();
        createdJournalItem?.Content.Should().Be(command.Content);
    }

    [Fact]
    public async Task Create_Should_ReturnNotFound_When_JournalDoesNotExist()
    {
        var command = new CreateJournalItemCommand(
            JournalId: 99999,
            Content: Faker.Lorem.Paragraph(),
            Mood: 5,
            TagIds: []
        );

        var response = await Client.PostAsJsonAsync("/api/journal-item", command);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Not Found");
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_ContentIsEmpty()
    {
        var journal = new Journal { Name = Faker.Lorem.Sentence(3), UserId = Guid.Parse(TestConstants.TestUserId) };
        var command = new CreateJournalItemCommand(
            JournalId: journal.Id,
            Content: string.Empty,
            Mood: 5,
            TagIds: []
        );
        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var response = await Client.PostAsJsonAsync("/api/journal-item", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_NonExistingTagsProvided()
    {
        var journal = new Journal { Name = Faker.Lorem.Sentence(3), UserId = Guid.Parse(TestConstants.TestUserId) };
        var command = new CreateJournalItemCommand(
            JournalId: journal.Id,
            Content: Faker.Lorem.Paragraph(),
            Mood: 5,
            TagIds: [999, 1000, 1001]
        );
        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var response = await Client.PostAsJsonAsync("/api/journal-item", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }


    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_MoodOutOfRange()
    {
        var journal = new Journal { Name = Faker.Lorem.Sentence(3), UserId = Guid.Parse(TestConstants.TestUserId) };
        var command = new CreateJournalItemCommand(
            JournalId: journal.Id,
            Content: Faker.Lorem.Paragraph(),
            Mood: 15,
            TagIds: []
        );
        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var response = await Client.PostAsJsonAsync("/api/journal-item", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

}
