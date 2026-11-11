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
            AdoptionCount = 12,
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
        Assert.Equal(12, createdMentor.AdoptionCount);
    }

    [Fact]
    public async Task CreatePublic_Should_DefaultAdoptionCountToZero_When_NotProvided()
    {
        var payload = new
        {
            Name = "Default Count Mentor",
            Description = "Public mentor created by admin",
            Characteristics = "Strategic,Pragmatic",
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
        Assert.Equal(0, createdMentor.AdoptionCount);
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
    public async Task UpdatePublic_Should_UpdateSystemOwnedPublicMentor_When_UserIsAdmin()
    {
        var mentor = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Public Mentor",
            description: "Initial public description",
            characteristics: "Focused",
            voiceProfile: "Clear and calm",
            avatarSource: "lucidicon:Sparkles",
            adoptionCount: 3,
            type: AiPersonaType.Archetype,
            visibility: AiPersonaVisibility.Public,
            status: EntityStatus.Active,
            userId: Guid.Empty);

        var payload = new
        {
            Id = mentor.Id,
            Name = "Updated Public Mentor",
            Description = "Updated public description",
            Characteristics = "Focused,Analytical",
            VoiceProfile = "Direct and practical",
            AvatarSource = "lucidicon:Bot",
            Type = AiPersonaType.Inspired.ToString(),
            AdoptionCount = 77,
        };

        var request = new HttpRequestMessage(HttpMethod.Put, "/api/ai-personas/public")
        {
            Content = JsonContent.Create(payload),
        };
        request.Headers.Add(TestConstants.TestAdminHeader, "true");

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedMentor = await DbContext.AiPersonas
            .AsNoTracking()
            .SingleAsync(x => x.Id == mentor.Id);

        Assert.Equal("Updated Public Mentor", updatedMentor.Name);
        Assert.Equal("Updated public description", updatedMentor.Description);
        Assert.Equal("Focused,Analytical", updatedMentor.Characteristics);
        Assert.Equal("Direct and practical", updatedMentor.VoiceProfile);
        Assert.Equal("lucidicon:Bot", updatedMentor.AvatarSource);
        Assert.Equal(AiPersonaType.Inspired, updatedMentor.Type);
        Assert.Equal(77, updatedMentor.AdoptionCount);
        Assert.Equal(AiPersonaVisibility.Public, updatedMentor.Visibility);
        Assert.Equal(Guid.Empty, updatedMentor.UserId);
        Assert.Equal(EntityStatus.Active, updatedMentor.Status);
    }

    [Fact]
    public async Task UpdatePublic_Should_ReturnForbidden_When_UserIsNotAdmin()
    {
        var mentor = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Public Mentor",
            description: "Initial public description",
            characteristics: "Focused",
            avatarSource: "lucidicon:Sparkles",
            type: AiPersonaType.Archetype,
            visibility: AiPersonaVisibility.Public,
            status: EntityStatus.Active,
            userId: Guid.Empty);

        var payload = new
        {
            Id = mentor.Id,
            Name = "Blocked Update",
            Description = "Should not update",
            Characteristics = "Focused",
            AvatarSource = "lucidicon:Bot",
            Type = AiPersonaType.Inspired.ToString(),
            AdoptionCount = 4,
        };

        var response = await Client.PutAsJsonAsync("/api/ai-personas/public", payload);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UpdatePublic_Should_ReturnNotFound_When_PublicAiPersonaDoesNotExist()
    {
        var payload = new
        {
            Id = 999999,
            Name = "Updated Public Mentor",
            Description = "Updated description",
            Characteristics = "Focused,Clear",
            AvatarSource = "lucidicon:Bot",
            Type = AiPersonaType.Archetype.ToString(),
            AdoptionCount = 10,
        };

        var request = new HttpRequestMessage(HttpMethod.Put, "/api/ai-personas/public")
        {
            Content = JsonContent.Create(payload),
        };
        request.Headers.Add(TestConstants.TestAdminHeader, "true");

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreatePublic_Should_ReturnBadRequest_When_AdoptionCountIsNegative()
    {
        var payload = new
        {
            Name = "Invalid Count Mentor",
            Description = "Public mentor created by admin",
            Characteristics = "Strategic,Pragmatic",
            AvatarSource = "lucidicon:Sparkles",
            Type = AiPersonaType.Archetype.ToString(),
            AdoptionCount = -1,
        };

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/ai-personas/public")
        {
            Content = JsonContent.Create(payload),
        };
        request.Headers.Add(TestConstants.TestAdminHeader, "true");

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdatePublic_Should_ReturnBadRequest_When_AdoptionCountIsNegative()
    {
        var mentor = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Public Mentor",
            description: "Initial public description",
            characteristics: "Focused",
            avatarSource: "lucidicon:Sparkles",
            type: AiPersonaType.Archetype,
            visibility: AiPersonaVisibility.Public,
            status: EntityStatus.Active,
            userId: Guid.Empty);

        var payload = new
        {
            Id = mentor.Id,
            Name = "Updated Public Mentor",
            Description = "Updated description",
            Characteristics = "Focused,Clear",
            AvatarSource = "lucidicon:Bot",
            Type = AiPersonaType.Archetype.ToString(),
            AdoptionCount = -4,
        };

        var request = new HttpRequestMessage(HttpMethod.Put, "/api/ai-personas/public")
        {
            Content = JsonContent.Create(payload),
        };
        request.Headers.Add(TestConstants.TestAdminHeader, "true");

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DeletePublic_Should_DeleteSystemOwnedPublicMentor_When_UserIsAdmin()
    {
        var mentor = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Delete Me",
            description: "Public mentor to delete",
            avatarSource: "lucidicon:Sparkles",
            type: AiPersonaType.Archetype,
            visibility: AiPersonaVisibility.Public,
            status: EntityStatus.Active,
            userId: Guid.Empty);

        var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/ai-personas/public/{mentor.Id}");
        request.Headers.Add(TestConstants.TestAdminHeader, "true");

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(await DbContext.AiPersonas.AnyAsync(x => x.Id == mentor.Id));
    }

    [Fact]
    public async Task DeletePublic_Should_ReturnForbidden_When_UserIsNotAdmin()
    {
        var mentor = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Delete Me",
            description: "Public mentor to delete",
            avatarSource: "lucidicon:Sparkles",
            type: AiPersonaType.Archetype,
            visibility: AiPersonaVisibility.Public,
            status: EntityStatus.Active,
            userId: Guid.Empty);

        var response = await Client.DeleteAsync($"/api/ai-personas/public/{mentor.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeletePublic_Should_ReturnNotFound_When_PublicAiPersonaDoesNotExist()
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, "/api/ai-personas/public/999999");
        request.Headers.Add(TestConstants.TestAdminHeader, "true");

        var response = await Client.SendAsync(request);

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
