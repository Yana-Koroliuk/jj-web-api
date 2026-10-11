using JAM.Domain.Abstractions;
using JAM.IntegrationTests.Abstractions;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace JAM.IntegrationTests.AiPersonas;

public class ArchiveAiPersonaTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Archive_Should_ReturnForbidden_When_UserHasNoProFeature()
    {
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Free Persona");

        var response = await Client.PutAsync($"/api/ai-personas/{aiPersona.Id}/archive", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Archive_Should_SetAiPersonaToArchived_When_UserHasProFeature()
    {
        await TestDataSeeder.GrantProFeatureAsync(DbContext);
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Pro Persona");

        var response = await Client.PutAsync($"/api/ai-personas/{aiPersona.Id}/archive", content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var updated = await DbContext.AiPersonas.AsNoTracking().SingleAsync(x => x.Id == aiPersona.Id);
        Assert.Equal(EntityStatus.Archived, updated.Status);
    }
}
