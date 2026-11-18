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

public class RestoreAiPersonaTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Restore_Should_SetAiPersonaToActive_When_AiPersonaExists()
    {
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Archived Persona", status: EntityStatus.Archived);

        var response = await Client.PutAsync($"/api/ai-personas/{aiPersona.Id}/restore", content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var updated = await DbContext.AiPersonas.AsNoTracking().SingleAsync(x => x.Id == aiPersona.Id);
        Assert.Equal(EntityStatus.Active, updated.Status);
    }

    [Fact]
    public async Task Restore_Should_ReturnForbidden_When_FreeUserReachedTotalAiPersonaLimit()
    {
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);

        var archived = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            type: AiPersonaType.Archetype,
            status: EntityStatus.Archived);

        var response = await Client.PutAsync($"/api/ai-personas/{archived.Id}/restore", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Quota Exceeded", problem.Title);
        Assert.Equal(StatusCodes.Status403Forbidden, problem.Status);
        Assert.Equal("QUOTA_EXCEEDED", GetExtensionValue(problem, "error"));
    }

    [Fact]
    public async Task Restore_Should_ReturnForbidden_When_FreeUserReachedCustomAiPersonaLimit()
    {
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var archivedCustom = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            type: AiPersonaType.Custom,
            status: EntityStatus.Archived);

        var response = await Client.PutAsync($"/api/ai-personas/{archivedCustom.Id}/restore", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Quota Exceeded", problem.Title);
        Assert.Equal(StatusCodes.Status403Forbidden, problem.Status);
        Assert.Equal("QUOTA_EXCEEDED", GetExtensionValue(problem, "error"));
        Assert.Contains("custom mentors", problem.Detail ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Restore_Should_Succeed_When_UserHasProFeature_And_FreeLimitsAreExceeded()
    {
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var archivedCustom = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            type: AiPersonaType.Custom,
            status: EntityStatus.Archived);

        await TestDataSeeder.GrantProFeatureAsync(DbContext);

        var response = await Client.PutAsync($"/api/ai-personas/{archivedCustom.Id}/restore", content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var updated = await DbContext.AiPersonas.AsNoTracking().SingleAsync(x => x.Id == archivedCustom.Id);
        Assert.Equal(EntityStatus.Active, updated.Status);
    }

    [Fact]
    public async Task Restore_Should_ReturnNotFound_When_AiPersonaDoesNotExist()
    {
        var response = await Client.PutAsync("/api/ai-personas/999999/restore", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Not Found", problem.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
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
