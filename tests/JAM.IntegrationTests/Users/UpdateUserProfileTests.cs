using JAM.Application.Abstractions.Exceptions;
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
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Validation Error", problem.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
    }

    [Fact]
    public async Task UpdateProfile_Should_ReturnConflict_When_UsernameOrEmailAlreadyExists()
    {
        ThrowOnUpdateUser(new ConflictException("Username or email already in use."));

        var command = new UpdateUserProfileCommand("John", "Doe", "john.doe", "john@jam.local");
        var response = await Client.PutAsJsonAsync("/api/users/profile", command);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Conflict", problem.Title);
        Assert.Equal(StatusCodes.Status409Conflict, problem.Status);
    }

    [Fact]
    public async Task UpdateProfile_Should_ReturnNotFound_When_IdentityProviderUserIsMissing()
    {
        ThrowOnUpdateUser(new NotFoundException("User profile with ID '123' was not found."));

        var command = new UpdateUserProfileCommand("John", "Doe", "john.doe", "john@jam.local");
        var response = await Client.PutAsJsonAsync("/api/users/profile", command);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Not Found", problem.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
    }

    [Fact]
    public async Task UpdateProfile_Should_ReturnBadGateway_When_IdentityProviderFails()
    {
        ThrowOnUpdateUser(new UpstreamDependencyException("Identity provider is currently unavailable."));

        var command = new UpdateUserProfileCommand("John", "Doe", "john.doe", "john@jam.local");
        var response = await Client.PutAsJsonAsync("/api/users/profile", command);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Bad Gateway", problem.Title);
        Assert.Equal(StatusCodes.Status502BadGateway, problem.Status);
    }
}
