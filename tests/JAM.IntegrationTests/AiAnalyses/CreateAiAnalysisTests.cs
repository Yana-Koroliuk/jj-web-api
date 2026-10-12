using JAM.Application.AiAnalyses.Create;
using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;
using JAM.Domain.Journals;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.AiAnalyses;

public class CreateAiAnalysisTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Create_Should_CreateAiAnalysis_When_CommandIsValid()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItem = new JournalItem
        {
            ContentPlain = Faker.Lorem.Paragraph(),
            JournalId = journal.Id,
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        var aiPersona = new AiPersona
        {
            Name = "Test Persona",
            Description = "Description for Test Persona",
            Characteristics = "Analytical, Creative",
            UserId = Guid.Parse(TestConstants.TestUserId),
            AvatarSource = "icon:Bot"
        };

        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.AiPersonas.AddAsync(aiPersona);
        await DbContext.SaveChangesAsync();

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id, false);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var aiAnalysisId = await response.Content.ReadFromJsonAsync<int>();
        Assert.True(aiAnalysisId > 0);

        var createdAnalysis = await DbContext.AiAnalyses.AsNoTracking().FirstOrDefaultAsync(x => x.Id == aiAnalysisId);
        Assert.NotNull(createdAnalysis);
        Assert.Equal(command.JournalItemId, createdAnalysis?.JournalItemId);
        Assert.Equal(command.AiPersonaId, createdAnalysis?.AiPersonaId);
        Assert.False(string.IsNullOrEmpty(createdAnalysis?.Insights));
    }

    [Fact]
    public async Task Create_Should_ReturnNotFound_When_AiPersonaDoesNotExist()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItem = new JournalItem
        {
            ContentPlain = Faker.Lorem.Paragraph(),
            JournalId = journal.Id,
        };

        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.SaveChangesAsync();

        var command = new CreateAiAnalysisCommand(journalItem.Id, int.MaxValue, false);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails?.Status);
    }

    [Fact]
    public async Task Create_Should_ReturnNotFound_When_JournalItemDoesNotExist()
    {
        var aiPersona = new AiPersona
        {
            Name = "Test Persona",
            Description = "Description for Test Persona",
            Characteristics = "Analytical, Creative",
            UserId = Guid.Parse(TestConstants.TestUserId),
            AvatarSource = "icon:Bot"
        };

        await DbContext.AiPersonas.AddAsync(aiPersona);
        await DbContext.SaveChangesAsync();

        var command = new CreateAiAnalysisCommand(int.MaxValue, aiPersona.Id, false);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails?.Status);
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_JournalItemIdIsInvalid()
    {
        var aiPersona = new AiPersona
        {
            Name = "Test Persona",
            Description = "Description for Test Persona",
            Characteristics = "Analytical, Creative",
            UserId = Guid.Parse(TestConstants.TestUserId),
            AvatarSource = "icon:Bot"
        };

        await DbContext.AiPersonas.AddAsync(aiPersona);
        await DbContext.SaveChangesAsync();

        var command = new CreateAiAnalysisCommand(-1, aiPersona.Id, false);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
        Assert.True(problemDetails?.Extensions.ContainsKey("errors"));
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_JournalItemContentIsEmpty()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Parse(TestConstants.TestUserId)
        };
        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItem = new JournalItem
        {
            ContentPlain = "                    ",
            JournalId = journal.Id,
            UserId = Guid.Parse(TestConstants.TestUserId)
        };
        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.SaveChangesAsync();

        var aiPersona = new AiPersona
        {
            Name = "Test Persona",
            Description = "Description for Test Persona",
            Characteristics = "Analytical, Creative",
            UserId = Guid.Parse(TestConstants.TestUserId),
            AvatarSource = "icon:Bot"
        };

        await DbContext.AiPersonas.AddAsync(aiPersona);
        await DbContext.SaveChangesAsync();

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id, false);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
        Assert.True(problemDetails?.Extensions.ContainsKey("errors"));
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_AiPersonaIdIsInvalid()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(4),
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItem = new JournalItem
        {
            ContentPlain = Faker.Lorem.Paragraph(),
            JournalId = journal.Id,
            UserId = Guid.Parse(TestConstants.TestUserId)
        };

        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.SaveChangesAsync();

        var command = new CreateAiAnalysisCommand(journalItem.Id, -1, false);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
        Assert.True(problemDetails?.Extensions.ContainsKey("errors"));
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_AiPersonaNameIsEmpty()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Parse(TestConstants.TestUserId)
        };
        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItem = new JournalItem
        {
            ContentPlain = Faker.Lorem.Paragraph(),
            JournalId = journal.Id,
            UserId = Guid.Parse(TestConstants.TestUserId)
        };
        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.SaveChangesAsync();

        var aiPersona = new AiPersona
        {
            Name = "",
            UserId = Guid.Parse(TestConstants.TestUserId),
            AvatarSource = "icon:Bot"
        };
        await DbContext.AiPersonas.AddAsync(aiPersona);
        await DbContext.SaveChangesAsync();

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id, false);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
        Assert.True(problemDetails?.Extensions.ContainsKey("errors"));
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_AiPersonaDescriptionIsEmpty()
    {
        var journal = new Journal
        {
            Name = Faker.Lorem.Sentence(3),
            UserId = Guid.Parse(TestConstants.TestUserId)
        };
        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItem = new JournalItem
        {
            ContentPlain = Faker.Lorem.Paragraph(),
            JournalId = journal.Id,
            UserId = Guid.Parse(TestConstants.TestUserId)
        };
        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.SaveChangesAsync();

        var aiPersona = new AiPersona
        {
            Name = "Test Persona",
            Description = "",
            UserId = Guid.Parse(TestConstants.TestUserId),
            AvatarSource = "icon:Bot"
        };
        await DbContext.AiPersonas.AddAsync(aiPersona);
        await DbContext.SaveChangesAsync();

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id, false);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
        Assert.True(problemDetails?.Extensions.ContainsKey("errors"));
    }
}
