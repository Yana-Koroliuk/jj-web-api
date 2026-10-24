using JAM.Application.DTOs;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.AiPersonas;

public class GetAiPersonaByIdTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetById_Should_ReturnAiPersona_When_AiPersonaExists()
    {
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Coach",
            voiceProfile: "Reflective and grounded");

        var response = await Client.GetAsync($"/api/ai-personas/{aiPersona.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var dto = await response.Content.ReadFromJsonAsync<AiPersonaDto>();
        Assert.NotNull(dto);
        Assert.Equal(aiPersona.Id, dto.Id);
        Assert.Equal(aiPersona.Name, dto.Name);
        Assert.Equal("Reflective and grounded", dto.VoiceProfile);
    }

    [Fact]
    public async Task GetById_Should_ReturnNotFound_When_AiPersonaDoesNotExist()
    {
        var response = await Client.GetAsync("/api/ai-personas/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Not Found", problem.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
    }
}
