using JAM.Application.AiPersonas.Create;
using JAM.IntegrationTests.Abstractions;
using JAM.Domain.AiPersonas;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace JAM.IntegrationTests.AiPersonas;

public class CreateAiPersonaQuotasTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Create_Should_ReturnForbidden_When_FreeUserReachedTotalAiPersonaLimit()
    {
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);

        var command = new CreateAiPersonaCommand(
            Name: "Extra Mentor",
            Description: "Description",
            Characteristics: "Focused",
            AvatarSource: "icon:Bot",
            Type: AiPersonaType.Custom.ToString());

        var response = await Client.PostAsJsonAsync("/api/ai-personas", command);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Quota Exceeded", problem.Title);
        Assert.Equal(StatusCodes.Status403Forbidden, problem.Status);
        Assert.Equal("QUOTA_EXCEEDED", GetExtensionValue(problem, "error"));
    }

    [Fact]
    public async Task Create_Should_ReturnForbidden_When_FreeUserReachedCustomAiPersonaLimit()
    {
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiPersonaCommand(
            Name: "Second Custom Mentor",
            Description: "Description",
            Characteristics: "Focused",
            AvatarSource: "icon:Bot",
            Type: AiPersonaType.Custom.ToString());

        var response = await Client.PostAsJsonAsync("/api/ai-personas", command);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Quota Exceeded", problem.Title);
        Assert.Equal(StatusCodes.Status403Forbidden, problem.Status);
        Assert.Equal("QUOTA_EXCEEDED", GetExtensionValue(problem, "error"));
        Assert.Contains("custom mentors", problem.Detail ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Create_Should_CreateAiPersona_When_FreeUserIsUnderLimits()
    {
        var command = new CreateAiPersonaCommand(
            Name: "New Mentor",
            Description: "Description",
            Characteristics: "Calm",
            AvatarSource: "icon:Bot",
            Type: AiPersonaType.Custom.ToString(),
            VoiceProfile: "Warm and practical");

        var response = await Client.PostAsJsonAsync("/api/ai-personas", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var id = await response.Content.ReadFromJsonAsync<int>();
        Assert.True(id > 0);

        var created = await DbContext.AiPersonas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        Assert.NotNull(created);
        Assert.Equal(command.Name, created!.Name);
        Assert.Equal(command.VoiceProfile, created.VoiceProfile);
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
