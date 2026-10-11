using JAM.Application.Tags.Create;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Tags;

public class CreateTagTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Create_Should_CreateTag_When_CommandIsValid()
    {
        var command = new CreateTagCommand("Sample Tag", "#FFFFFF");

        var response = await Client.PostAsJsonAsync("/api/tags", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var tagId = await response.Content.ReadFromJsonAsync<int>();
        Assert.True(tagId > 0);

        var createdTag = await DbContext.Tags.AsNoTracking().FirstOrDefaultAsync(x => x.Id == tagId);
        Assert.NotNull(createdTag);
        Assert.Equal(command.Name, createdTag?.Name);
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_NameIsEmpty()
    {
        var command = new CreateTagCommand(string.Empty, "#FFFFFF");

        var response = await Client.PostAsJsonAsync("/api/tags", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
        Assert.True(problemDetails?.Extensions.ContainsKey("errors"));
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_NameExceedsMaxLength()
    {
        var command = new CreateTagCommand(new string('a', 31), "#FFFFFF");

        var response = await Client.PostAsJsonAsync("/api/tags", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
        Assert.True(problemDetails?.Extensions.ContainsKey("errors"));
    }
}
