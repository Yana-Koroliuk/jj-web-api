using FluentAssertions;
using JAM.Application.DTOs;
using JAM.Domain.Entities;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Tags;

public class GetAllTagsTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetAll_Should_ReturnTags_When_TagsExist()
    {
        var tags = new List<Tag>
        {
            new() { Name = "Tag1", Color="#1DAADB", UserId = Guid.Parse(TestConstants.TestUserId) },
            new() { Name = "Tag2", Color="#0EB9F5", UserId = Guid.Parse(TestConstants.TestUserId) }
        };

        await DbContext.Tags.AddRangeAsync(tags);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync("/api/tags");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var tagDtos = await response.Content.ReadFromJsonAsync<List<TagDto>>();
        tagDtos.Should().NotBeNull();
        tagDtos.Should().HaveCount(tags.Count);
    }

    [Fact]
    public async Task GetAll_Should_ReturnEmptyList_When_NoTagsExist()
    {
        var response = await Client.GetAsync("/api/tags");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var tagDtos = await response.Content.ReadFromJsonAsync<List<TagDto>>();
        tagDtos.Should().NotBeNull();
        tagDtos.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAll_Should_ReturnOnlyTagsOwnedByUser()
    {
        var userTags = new List<Tag>
        {
            new() { Name = "UserTag1", Color="#1DDBCA", UserId = Guid.Parse(TestConstants.TestUserId) },
            new() { Name = "UserTag2", Color="#A45DDB", UserId = Guid.Parse(TestConstants.TestUserId) }
        };

        var otherUserTags = new List<Tag>
        {
            new() { Name = "OtherTag1", UserId = Guid.Empty },
        };

        await DbContext.Tags.AddRangeAsync(userTags);
        await DbContext.Tags.AddRangeAsync(otherUserTags);
        await DbContext.SaveChangesAsync();

        var response = await Client.GetAsync("/api/tags");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var tagDtos = await response.Content.ReadFromJsonAsync<List<TagDto>>();
        tagDtos.Should().NotBeNull();
        tagDtos.Should().HaveCount(userTags.Count);
    }
}
