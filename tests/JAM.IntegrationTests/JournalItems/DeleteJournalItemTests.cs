using FluentAssertions;
using JAM.Domain.JournalItems;
using JAM.Domain.Journals;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.JournalItems;
public class DeleteJournalItemTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Delete_Should_RemoveJournalItem_When_ItExists()
    {
        var journal = new Journal { Name = Faker.Lorem.Sentence(3), UserId = Guid.Parse(TestConstants.TestUserId) };
        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItem = new JournalItem
        {
            JournalId = journal.Id,
            ContentPlain = Faker.Lorem.Paragraph(),
            Mood = 5,
            UserId = Guid.Parse(TestConstants.TestUserId)
        };
        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.SaveChangesAsync();

        var response = await Client.DeleteAsync($"/api/journal-items/{journalItem.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var deletedJournalItem = await DbContext.JournalItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == journalItem.Id);
        deletedJournalItem.Should().BeNull();
    }

    [Fact]
    public async Task Delete_Should_ReturnNotFound_When_ItDoesNotExist()
    {
        var response = await Client.DeleteAsync("/api/journal-items/99999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Not Found");
    }
}
