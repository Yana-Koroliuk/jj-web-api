using FluentAssertions;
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

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var tagId = await response.Content.ReadFromJsonAsync<int>();
        tagId.Should().BePositive();

        var createdTag = await DbContext.Tags.AsNoTracking().FirstOrDefaultAsync(x => x.Id == tagId);
        createdTag.Should().NotBeNull();
        createdTag?.Name.Should().Be(command.Name);
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_NameIsEmpty()
    {
        var command = new CreateTagCommand(string.Empty, "#FFFFFF");

        var response = await Client.PostAsJsonAsync("/api/tags", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Validation Error");
        problemDetails?.Status.Should().Be(StatusCodes.Status400BadRequest);
        problemDetails?.Extensions.Should().ContainKey("errors");
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_NameExceedsMaxLength()
    {
        var command = new CreateTagCommand(new string('a', 31), "#FFFFFF");

        var response = await Client.PostAsJsonAsync("/api/tags", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Validation Error");
        problemDetails?.Status.Should().Be(StatusCodes.Status400BadRequest);
        problemDetails?.Extensions.Should().ContainKey("errors");
    }
}
