using JAM.Application.DTOs;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Journals;

public class GetTagsByJournalIdTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetTags_Should_ReturnEmptyList_When_JournalHasNoTags()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "No Tags");

        var response = await Client.GetAsync($"/api/journals/{journal.Id}/tags");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var tags = await response.Content.ReadFromJsonAsync<List<TagDto>>();
        Assert.NotNull(tags);
        Assert.Empty(tags);
    }

    [Fact]
    public async Task GetTags_Should_ReturnNotFound_When_JournalDoesNotExist()
    {
        var response = await Client.GetAsync("/api/journals/999999/tags");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Not Found", problem.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
    }
}
