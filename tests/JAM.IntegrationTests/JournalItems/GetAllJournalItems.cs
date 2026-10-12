using JAM.Application.DTOs;
using JAM.Domain.JournalItems;
using JAM.Domain.Journals;
using JAM.IntegrationTests.Abstractions;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.JournalItems;

public class GetAllJournalItems(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetAll_Should_ReturnAllJournalItems_When_TheyExist()
    {
        var journal1 = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Parse(TestConstants.TestUserId)
        };
        var journal2 = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.Journals.AddAsync(journal1);
        await DbContext.Journals.AddAsync(journal2);

        await DbContext.SaveChangesAsync();

        var journalItems = new List<JournalItem>
        {
            new() { JournalId = journal1.Id, ContentPlain = Faker.Lorem.Paragraph(), Mood = 3, UserId = Guid.Parse(TestConstants.TestUserId) },
            new() { JournalId = journal2.Id, ContentPlain = Faker.Lorem.Paragraph(), Mood = 5, UserId = Guid.Parse(TestConstants.TestUserId) }
        };

        await DbContext.JournalItems.AddRangeAsync(journalItems);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync("/api/journal-items");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var journalItemDtos = await response.Content.ReadFromJsonAsync<List<JournalItemDto>>();
        Assert.NotNull(journalItemDtos);
        Assert.Equal(journalItems.Count, journalItemDtos.Count);
    }
}
