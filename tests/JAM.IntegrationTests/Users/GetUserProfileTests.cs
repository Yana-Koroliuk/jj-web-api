using JAM.Application.Abstractions.Exceptions;
using JAM.Application.DTOs;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Users;

public class GetUserProfileTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetProfile_Should_ReturnCurrentUserProfile()
    {
        var response = await Client.GetAsync("/api/users/profile");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var profile = await response.Content.ReadFromJsonAsync<UserProfileDto>();
        Assert.NotNull(profile);
        Assert.Equal("Test", profile.FirstName);
        Assert.Equal("User", profile.LastName);
        Assert.Equal("test.user", profile.Username);
        Assert.Equal("test.user@jam.local", profile.Email);
    }

    [Fact]
    public async Task GetProfile_Should_ReturnNotFound_When_IdentityProviderUserIsMissing()
    {
        ThrowOnGetUser(new NotFoundException("User profile with ID '123' was not found."));

        var response = await Client.GetAsync("/api/users/profile");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Not Found", problem.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
    }

    [Fact]
    public async Task GetProfile_Should_ReturnBadGateway_When_IdentityProviderFails()
    {
        ThrowOnGetUser(new UpstreamDependencyException("Identity provider is currently unavailable."));

        var response = await Client.GetAsync("/api/users/profile");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Bad Gateway", problem.Title);
        Assert.Equal(StatusCodes.Status502BadGateway, problem.Status);
    }
}
