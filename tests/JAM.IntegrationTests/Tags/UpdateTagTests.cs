using JAM.Application.Tags.Update;
using JAM.Domain.Tags;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Tags;

public class UpdateTagTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Update_Should_UpdateTag_When_CommandIsValid()
    {
        var tag = new Tag
        {
            Name = "Initial Tag",
            Color = "#FFFFFF",
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.Tags.AddAsync(tag);
        await DbContext.SaveChangesAsync();

        var command = new UpdateTagCommand(tag.Id, "Updated Tag", "#000000");

        var response = await Client.PutAsJsonAsync("/api/tags", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedTag = await DbContext.Tags.AsNoTracking().FirstOrDefaultAsync(x => x.Id == tag.Id);
        Assert.NotNull(updatedTag);
        Assert.Equal(command.Name, updatedTag?.Name);
    }

    [Fact]
    public async Task Update_Should_ReturnNotFound_When_TagDoesNotExist()
    {
        var command = new UpdateTagCommand(int.MaxValue, "Updated Tag", "#FFFFFF");

        var response = await Client.PutAsJsonAsync("/api/tags", command);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails?.Status);
    }

    [Fact]
    public async Task Update_Should_ReturnBadRequest_When_NameIsEmpty()
    {
        var tag = new Tag
        {
            Name = "Initial Tag",
            Color = "#FFFFFF",
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.Tags.AddAsync(tag);
        await DbContext.SaveChangesAsync();

        var command = new UpdateTagCommand(tag.Id, string.Empty, "#000000");

        var response = await Client.PutAsJsonAsync("/api/tags", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
        Assert.True(problemDetails?.Extensions.ContainsKey("errors"));
    }
}
