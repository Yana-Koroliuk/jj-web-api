using JAM.Application.Feedback.Create;
using JAM.Domain.Feedback;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Feedback;

public class CreateFeedbackTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Create_Should_CreateFeedback_When_CommandIsValid()
    {
        var command = new CreateFeedbackCommand("Bug", "  The feedback dialog closes unexpectedly.  ");

        var response = await Client.PostAsJsonAsync("/api/feedback", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var feedbackId = await response.Content.ReadFromJsonAsync<int>();
        Assert.True(feedbackId > 0);

        var createdFeedback = await DbContext.UserFeedbacks
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == feedbackId);

        Assert.NotNull(createdFeedback);
        Assert.Equal(Guid.Parse(TestConstants.TestUserId), createdFeedback!.UserId);
        Assert.Equal(TestConstants.TestUserEmail, createdFeedback.Email);
        Assert.Equal(FeedbackCategory.Bug, createdFeedback.Category);
        Assert.Equal("The feedback dialog closes unexpectedly.", createdFeedback.Message);
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_MessageIsEmpty()
    {
        var command = new CreateFeedbackCommand("General", "   ");

        var response = await Client.PostAsJsonAsync("/api/feedback", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails.Status);
        Assert.True(problemDetails.Extensions.ContainsKey("errors"));
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_MessageExceedsMaxLength()
    {
        var command = new CreateFeedbackCommand("Idea", new string('a', 2001));

        var response = await Client.PostAsJsonAsync("/api/feedback", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails.Status);
        Assert.True(problemDetails.Extensions.ContainsKey("errors"));
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_CategoryIsInvalid()
    {
        var command = new CreateFeedbackCommand("Question", "Please add bulk export.");

        var response = await Client.PostAsJsonAsync("/api/feedback", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails!.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails.Status);
        Assert.True(problemDetails.Extensions.ContainsKey("errors"));
    }

    [Fact]
    public async Task Create_Should_PersistCategoryAsString()
    {
        var command = new CreateFeedbackCommand("Idea", "Add keyboard shortcuts for the dashboard.");

        var response = await Client.PostAsJsonAsync("/api/feedback", command);

        response.EnsureSuccessStatusCode();

        var feedbackId = await response.Content.ReadFromJsonAsync<int>();

        await DbContext.Database.OpenConnectionAsync();

        try
        {
            await using var dbCommand = DbContext.Database.GetDbConnection().CreateCommand();
            dbCommand.CommandText = "SELECT [Category] FROM [UserFeedbacks] WHERE [Id] = @id";

            var idParameter = dbCommand.CreateParameter();
            idParameter.ParameterName = "@id";
            idParameter.Value = feedbackId;
            dbCommand.Parameters.Add(idParameter);

            var persistedCategory = await dbCommand.ExecuteScalarAsync();

            Assert.Equal("Idea", persistedCategory?.ToString());
        }
        finally
        {
            await DbContext.Database.CloseConnectionAsync();
        }
    }
}
