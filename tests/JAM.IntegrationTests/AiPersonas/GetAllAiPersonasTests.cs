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
    public async Task GetAll_Should_ReturnOnlyCurrentUserPrivateAiPersonas()
    {
        await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mine Private", visibility: AiPersonaVisibility.Private);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Mine Public", visibility: AiPersonaVisibility.Public);
        await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Other User Private",
            visibility: AiPersonaVisibility.Private,
            userId: Guid.NewGuid());

        var response = await Client.GetAsync("/api/ai-personas");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var aiPersonas = await response.Content.ReadFromJsonAsync<List<AiPersonaDto>>();
        Assert.NotNull(aiPersonas);
        Assert.Single(aiPersonas);
        Assert.Contains(aiPersonas, x => x.Name == "Mine Private");
        Assert.DoesNotContain(aiPersonas, x => x.Name == "Mine Public");
        Assert.DoesNotContain(aiPersonas, x => x.Name == "Other User Private");
    }

    [Fact]
    public async Task GetAll_Should_ExcludeCurrentUserPublicPersonas()
    {
        await TestDataSeeder.AddAiPersonaAsync(DbContext, name: "Current User Public", visibility: AiPersonaVisibility.Public);

        var response = await Client.GetAsync("/api/ai-personas");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var aiPersonas = await response.Content.ReadFromJsonAsync<List<AiPersonaDto>>();
        Assert.NotNull(aiPersonas);
        Assert.Empty(aiPersonas);
    }

    [Fact]
    public async Task GetAll_Should_ReturnBadRequest_When_StatusFilterIsInvalid()
    {
        var response = await Client.GetAsync("/api/ai-personas?status=invalid-value");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Validation Error", problem.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
    }
}
