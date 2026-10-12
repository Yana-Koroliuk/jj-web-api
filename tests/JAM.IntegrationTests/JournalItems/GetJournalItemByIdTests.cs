using JAM.Application.DTOs;
using JAM.Domain.JournalItems;
using JAM.Domain.Journals;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.JournalItems;
public class GetJournalItemByIdTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetById_Should_ReturnJournalItem_When_ItExists()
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

        var response = await Client.GetAsync($"/api/journal-items/{journalItem.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var journalItemDto = await response.Content.ReadFromJsonAsync<JournalItemDto>();
        Assert.NotNull(journalItemDto);
        Assert.Equal(journalItem.Id, journalItemDto?.Id);
        Assert.Equal(journalItem.ContentPlain, journalItemDto?.ContentPlain);
    }

    [Fact]
    public async Task GetById_Should_ReturnNotFound_When_ItDoesNotExist()
    {
        var response = await Client.GetAsync("/api/journal-items/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
    }
}
