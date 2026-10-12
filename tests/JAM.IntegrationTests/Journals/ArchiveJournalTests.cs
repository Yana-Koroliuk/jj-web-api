using JAM.Domain.Abstractions;
using JAM.IntegrationTests.Abstractions;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace JAM.IntegrationTests.Journals;

public class ArchiveJournalTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Archive_Should_ReturnForbidden_When_UserHasNoProFeature()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Free Journal");

        var response = await Client.PutAsync($"/api/journals/{journal.Id}/archive", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Archive_Should_ArchiveJournal_When_UserHasProFeature()
    {
        await TestDataSeeder.GrantProFeatureAsync(DbContext);
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Pro Journal");

        var response = await Client.PutAsync($"/api/journals/{journal.Id}/archive", content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var updated = await DbContext.Journals.AsNoTracking().SingleAsync(x => x.Id == journal.Id);
        Assert.Equal(EntityStatus.Archived, updated.Status);
    }
}
