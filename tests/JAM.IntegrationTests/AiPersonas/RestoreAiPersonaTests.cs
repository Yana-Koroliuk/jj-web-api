using JAM.Domain.Abstractions;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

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
    public async Task Restore_Should_ReturnNotFound_When_AiPersonaDoesNotExist()
    {
        var response = await Client.PutAsync("/api/ai-personas/999999/restore", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Not Found", problem.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
    }
}
