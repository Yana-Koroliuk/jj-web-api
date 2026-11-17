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

public class AdoptAiPersonaTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Adopt_Should_ClonePublicAiPersona_When_AiPersonaIsAdoptable()
    {
        var source = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Public Source",
            voiceProfile: "Stoic and concise",
            type: AiPersonaType.Archetype,
            visibility: AiPersonaVisibility.Public,
            status: EntityStatus.Active,
            userId: Guid.NewGuid());

        var response = await Client.PostAsync($"/api/ai-personas/{source.Id}/adopt", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var adoptedId = await response.Content.ReadFromJsonAsync<int>();
        Assert.True(adoptedId > 0);

        var adopted = await DbContext.AiPersonas.AsNoTracking().SingleAsync(x => x.Id == adoptedId);
        Assert.Equal(TestDataSeeder.TestUserGuid, adopted.UserId);
        Assert.Equal(AiPersonaVisibility.Private, adopted.Visibility);
        Assert.Equal(source.Name, adopted.Name);
        Assert.Equal(source.VoiceProfile, adopted.VoiceProfile);

        var updatedSource = await DbContext.AiPersonas.AsNoTracking().SingleAsync(x => x.Id == source.Id);
        Assert.Equal(1, updatedSource.AdoptionCount);
    }

    [Fact]
    public async Task Adopt_Should_ReturnForbidden_When_FreeUserReachedTotalAiPersonaLimit()
    {
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);

        var source = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Public Source",
            type: AiPersonaType.Archetype,
            visibility: AiPersonaVisibility.Public,
            status: EntityStatus.Active,
            userId: Guid.NewGuid());

        var response = await Client.PostAsync($"/api/ai-personas/{source.Id}/adopt", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Quota Exceeded", problem.Title);
        Assert.Equal(StatusCodes.Status403Forbidden, problem.Status);
        Assert.Equal("QUOTA_EXCEEDED", GetExtensionValue(problem, "error"));
        Assert.Contains("mentors", problem.Detail ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Adopt_Should_ReturnForbidden_When_FreeUserReachedCustomAiPersonaLimit()
    {
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var source = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Public Custom Source",
            type: AiPersonaType.Custom,
            visibility: AiPersonaVisibility.Public,
            status: EntityStatus.Active,
            userId: Guid.NewGuid());

        var response = await Client.PostAsync($"/api/ai-personas/{source.Id}/adopt", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Quota Exceeded", problem.Title);
        Assert.Equal(StatusCodes.Status403Forbidden, problem.Status);
        Assert.Equal("QUOTA_EXCEEDED", GetExtensionValue(problem, "error"));
        Assert.Contains("custom mentors", problem.Detail ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Adopt_Should_ReturnBadRequest_When_UserAdoptsOwnAiPersona()
    {
        var source = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Own Public Persona",
            visibility: AiPersonaVisibility.Public,
            status: EntityStatus.Active,
            userId: TestDataSeeder.TestUserGuid);

        var response = await Client.PostAsync($"/api/ai-personas/{source.Id}/adopt", content: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Bad Request", problem.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
    }

    [Fact]
    public async Task Adopt_Should_ReturnBadRequest_When_SourceIsNotAdoptable_EvenWhenFreeUserIsAtLimit()
    {
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);

        var source = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Archived Public Source",
            type: AiPersonaType.Archetype,
            visibility: AiPersonaVisibility.Public,
            status: EntityStatus.Archived,
            userId: Guid.NewGuid());

        var response = await Client.PostAsync($"/api/ai-personas/{source.Id}/adopt", content: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Bad Request", problem.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
    }

    private static string? GetExtensionValue(ProblemDetails problemDetails, string key)
    {
        if (!problemDetails.Extensions.TryGetValue(key, out var value) || value is null)
        {
            return null;
        }

        if (value is JsonElement element)
        {
            return element.ValueKind == JsonValueKind.String ? element.GetString() : element.ToString();
        }

        return value.ToString();
    }
}
