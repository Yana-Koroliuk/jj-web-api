using JAM.Application.DTOs;
using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.AiPersonas;

public class GetAllAiPersonasTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetAll_Should_ReturnOnlyCurrentUserAiPersonas()
    {
        await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mine A", visibility: AiPersonaVisibility.Private);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mine B", visibility: AiPersonaVisibility.Public);
        await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Other User",
            visibility: AiPersonaVisibility.Public,
            userId: Guid.NewGuid());

        var response = await Client.GetAsync("/api/ai-personas");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var aiPersonas = await response.Content.ReadFromJsonAsync<List<AiPersonaDto>>();
        Assert.NotNull(aiPersonas);
        Assert.Equal(2, aiPersonas.Count);
        Assert.DoesNotContain(aiPersonas, x => x.Name == "Other User");
    }

    [Fact]
    public async Task GetAll_Should_ReturnBadRequest_When_VisibilityFilterIsInvalid()
    {
        var response = await Client.GetAsync("/api/ai-personas?visibility=invalid-value");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Validation Error", problem.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
    }
}
