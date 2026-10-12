using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.AiPersonas;

public class AdoptAiPersonaTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Adopt_Should_ClonePublicAiPersona_When_AiPersonaIsAdoptable()
    {
        var source = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Public Source",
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

        var updatedSource = await DbContext.AiPersonas.AsNoTracking().SingleAsync(x => x.Id == source.Id);
        Assert.Equal(1, updatedSource.AdoptionCount);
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
}
