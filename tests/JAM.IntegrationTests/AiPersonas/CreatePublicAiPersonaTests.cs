using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace JAM.IntegrationTests.AiPersonas;

public class CreatePublicAiPersonaTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task CreatePublic_Should_CreateSystemOwnedPublicMentor_When_UserIsAdmin()
    {
        var payload = new
        {
            Name = "System Mentor",
            Description = "Public mentor created by admin",
            Characteristics = "Strategic,Pragmatic",
            VoiceProfile = "Direct and systems-focused",
            AvatarSource = "lucidicon:Sparkles",
            Type = AiPersonaType.Archetype.ToString(),
        };

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/ai-personas/public")
        {
            Content = JsonContent.Create(payload),
        };
        request.Headers.Add(TestConstants.TestAdminHeader, "true");

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var createdId = await response.Content.ReadFromJsonAsync<int>();
        Assert.True(createdId > 0);

        var createdMentor = await DbContext.AiPersonas.SingleAsync(x => x.Id == createdId);
        Assert.Equal(AiPersonaVisibility.Public, createdMentor.Visibility);
        Assert.Equal(EntityStatus.Active, createdMentor.Status);
        Assert.Equal(Guid.Empty, createdMentor.UserId);
        Assert.Equal("system", createdMentor.CreatedBy);
        Assert.Equal("Direct and systems-focused", createdMentor.VoiceProfile);
    }

    [Fact]
    public async Task CreatePublic_Should_ReturnForbidden_When_UserIsNotAdmin()
    {
        var payload = new
        {
            Name = "Blocked Mentor",
            Description = "Should not be created",
            Characteristics = "Focused",
            AvatarSource = "lucidicon:Sparkles",
            Type = AiPersonaType.Archetype.ToString(),
        };

        var response = await Client.PostAsJsonAsync("/api/ai-personas/public", payload);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_Should_AlwaysCreatePrivateMentor_EvenIfPublicVisibilityIsProvided()
    {
        var payload = new
        {
            Name = "Regular Mentor",
            Description = "Regular mentor",
            Characteristics = "Helpful",
            AvatarSource = "lucidicon:Sparkles",
            Type = AiPersonaType.Custom.ToString(),
            Visibility = AiPersonaVisibility.Public.ToString(),
        };

        var response = await Client.PostAsJsonAsync("/api/ai-personas", payload);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var createdId = await response.Content.ReadFromJsonAsync<int>();
        Assert.True(createdId > 0);

        var createdMentor = await DbContext.AiPersonas.SingleAsync(x => x.Id == createdId);
        Assert.Equal(AiPersonaVisibility.Private, createdMentor.Visibility);
        Assert.Equal(Guid.Parse(TestConstants.TestUserId), createdMentor.UserId);
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_NameIsEmpty()
    {
        var payload = new
        {
            Name = "",
            Description = "Regular mentor",
            Characteristics = "Helpful",
            AvatarSource = "lucidicon:Sparkles",
            Type = AiPersonaType.Custom.ToString(),
        };

        var response = await Client.PostAsJsonAsync("/api/ai-personas", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Validation Error", problem.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
    }

    [Fact]
    public async Task Update_Should_NotPromoteMentorToPublic_EvenIfPublicVisibilityIsProvided()
    {
        var mentor = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Existing Mentor",
            description: "Initial description",
            characteristics: "Focused",
            avatarSource: "lucidicon:Sparkles",
            type: AiPersonaType.Custom,
            visibility: AiPersonaVisibility.Private,
            status: EntityStatus.Active);

        var updatePayload = new
        {
            Id = mentor.Id,
            Name = "Updated Mentor",
            Description = "Updated description",
            Characteristics = "Focused,Clear",
            VoiceProfile = "Calm, precise and practical",
            AvatarSource = "lucidicon:Bot",
            Visibility = AiPersonaVisibility.Public.ToString(),
        };

        var response = await Client.PutAsJsonAsync("/api/ai-personas", updatePayload);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedMentor = await DbContext.AiPersonas
            .AsNoTracking()
            .SingleAsync(x => x.Id == mentor.Id);
        Assert.Equal(AiPersonaVisibility.Private, updatedMentor.Visibility);
        Assert.Equal("Calm, precise and practical", updatedMentor.VoiceProfile);
    }

    [Fact]
    public async Task Update_Should_ReturnNotFound_When_AiPersonaDoesNotExist()
    {
        var updatePayload = new
        {
            Id = 999999,
            Name = "Updated Mentor",
            Description = "Updated description",
            Characteristics = "Focused,Clear",
            AvatarSource = "lucidicon:Bot",
        };

        var response = await Client.PutAsJsonAsync("/api/ai-personas", updatePayload);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetPublic_Should_IncludeSystemOwnedMentor()
    {
        var createPayload = new
        {
            Name = "Visible Public Mentor",
            Description = "Should appear in public list",
            Characteristics = "Calm",
            AvatarSource = "lucidicon:Sparkles",
            Type = AiPersonaType.Inspired.ToString(),
        };

        var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/ai-personas/public")
        {
            Content = JsonContent.Create(createPayload),
        };
        createRequest.Headers.Add(TestConstants.TestAdminHeader, "true");

        var createResponse = await Client.SendAsync(createRequest);
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var createdId = await createResponse.Content.ReadFromJsonAsync<int>();
        Assert.True(createdId > 0);

        var getPublicResponse = await Client.GetAsync("/api/ai-personas/public?page=1&pageSize=8");
        Assert.Equal(HttpStatusCode.OK, getPublicResponse.StatusCode);

        var json = await getPublicResponse.Content.ReadAsStringAsync();
        using var jsonDoc = JsonDocument.Parse(json);
        var ids = jsonDoc.RootElement
            .GetProperty("items")
            .EnumerateArray()
            .Select(x => x.GetProperty("id").GetInt32())
            .ToList();

        Assert.Contains(createdId, ids);
    }

    [Fact]
    public async Task GetPublic_Should_ReturnBadRequest_When_PageIsInvalid()
    {
        var response = await Client.GetAsync("/api/ai-personas/public?page=0&pageSize=8");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Validation Error", problem.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
    }
}
