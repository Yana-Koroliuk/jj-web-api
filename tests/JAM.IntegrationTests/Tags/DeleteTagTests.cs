using FluentAssertions;
using JAM.Domain.Entities;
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

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var deletedTag = await DbContext.Tags.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tag.Id);
        deletedTag.Should().BeNull();
    }

    [Fact]
    public async Task Delete_Should_ReturnNotFound_When_TagDoesNotExist()
    {
        var tagId = int.MaxValue;

        var response = await Client.DeleteAsync($"/api/tags/{tagId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Not Found");
        problemDetails?.Status.Should().Be(StatusCodes.Status404NotFound);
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

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Not Found");
        problemDetails?.Status.Should().Be(StatusCodes.Status404NotFound);
    }
}
