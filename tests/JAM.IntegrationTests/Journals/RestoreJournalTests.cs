using JAM.Domain.Abstractions;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Journals;

public class RestoreJournalTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Restore_Should_SetJournalToActive_When_JournalExists()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Archived Journal", status: EntityStatus.Archived);

        var response = await Client.PutAsync($"/api/journals/{journal.Id}/restore", content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var updated = await DbContext.Journals.AsNoTracking().SingleAsync(x => x.Id == journal.Id);
        Assert.Equal(EntityStatus.Active, updated.Status);
    }

    [Fact]
    public async Task Restore_Should_ReturnNotFound_When_JournalDoesNotExist()
    {
        var response = await Client.PutAsync("/api/journals/999999/restore", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Not Found", problem.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
    }
}
