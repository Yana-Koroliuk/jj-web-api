using JAM.Application.Users.UpdateProfile;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Users;

public class UpdateUserProfileTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task UpdateProfile_Should_ReturnNoContent_When_CommandIsValid()
    {
        var command = new UpdateUserProfileCommand("John", "Doe", "john.doe", "john@jam.local");

        var response = await Client.PutAsJsonAsync("/api/users/profile", command);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task UpdateProfile_Should_ReturnBadRequest_When_CommandIsInvalid()
    {
        var command = new UpdateUserProfileCommand(string.Empty, string.Empty, string.Empty, "invalid-email");

        var response = await Client.PutAsJsonAsync("/api/users/profile", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Validation Error", problem.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
    }
}
