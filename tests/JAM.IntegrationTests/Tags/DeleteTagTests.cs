using JAM.Domain.Tags;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Tags;

public class DeleteTagTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Delete_Should_RemoveTag_When_TagExists()
    {
        var tag = new Tag
        {
            Name = "Sample Tag",
            Color = "#FFFFFF",
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.Tags.AddAsync(tag);
        await DbContext.SaveChangesAsync();

        var response = await Client.DeleteAsync($"/api/tags/{tag.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var deletedTag = await DbContext.Tags.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tag.Id);
        Assert.Null(deletedTag);
    }

    [Fact]
    public async Task Delete_Should_ReturnNotFound_When_TagDoesNotExist()
    {
        var tagId = int.MaxValue;

        var response = await Client.DeleteAsync($"/api/tags/{tagId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails?.Status);
    }

    [Fact]
    public async Task Delete_Should_ReturnNotFound_When_TagNotOwnedByUser()
    {
        var tag = new Tag
        {
            Name = "Sample Tag",
            Color = "#FFFFFF",
            UserId = Guid.Empty
        };

        await DbContext.Tags.AddAsync(tag);
        await DbContext.SaveChangesAsync();

        var response = await Client.DeleteAsync($"/api/tags/{tag.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails?.Status);
    }
}
