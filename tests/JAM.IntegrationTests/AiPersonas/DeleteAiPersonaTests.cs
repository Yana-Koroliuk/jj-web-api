using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.AiPersonas;

public class DeleteAiPersonaTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Delete_Should_RemoveAiPersona_When_AiPersonaExists()
    {
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "To Delete");

        var response = await Client.DeleteAsync($"/api/ai-personas/{aiPersona.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var deleted = await DbContext.AiPersonas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == aiPersona.Id);
        Assert.Null(deleted);
    }

    [Fact]
    public async Task Delete_Should_ReturnNotFound_When_AiPersonaDoesNotExist()
    {
        var response = await Client.DeleteAsync("/api/ai-personas/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Not Found", problem.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
    }
}
