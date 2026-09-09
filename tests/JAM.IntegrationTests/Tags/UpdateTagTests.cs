using FluentAssertions;
using JAM.Application.Tags.Update;
using JAM.Domain.Entities;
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

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var updatedTag = await DbContext.Tags.AsNoTracking().FirstOrDefaultAsync(x => x.Id == tag.Id);
        updatedTag.Should().NotBeNull();
        updatedTag?.Name.Should().Be(command.Name);
    }

    [Fact]
    public async Task Update_Should_ReturnNotFound_When_TagDoesNotExist()
    {
        var command = new UpdateTagCommand(int.MaxValue, "Updated Tag", "#FFFFFF");

        var response = await Client.PutAsJsonAsync("/api/tags", command);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Not Found");
        problemDetails?.Status.Should().Be(StatusCodes.Status404NotFound);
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

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Validation Error");
        problemDetails?.Status.Should().Be(StatusCodes.Status400BadRequest);
        problemDetails?.Extensions.Should().ContainKey("errors");
    }
}
