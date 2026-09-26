using FluentAssertions;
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

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var aiAnalysisId = await response.Content.ReadFromJsonAsync<int>();
        aiAnalysisId.Should().BePositive();

        var createdAnalysis = await DbContext.AiAnalyses.AsNoTracking().FirstOrDefaultAsync(x => x.Id == aiAnalysisId);
        createdAnalysis.Should().NotBeNull();
        createdAnalysis?.JournalItemId.Should().Be(command.JournalItemId);
        createdAnalysis?.AiPersonaId.Should().Be(command.AiPersonaId);
        createdAnalysis?.Insights.Should().NotBeNullOrEmpty();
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

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Not Found");
        problemDetails?.Status.Should().Be(StatusCodes.Status404NotFound);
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

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Not Found");
        problemDetails?.Status.Should().Be(StatusCodes.Status404NotFound);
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

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Validation Error");
        problemDetails?.Status.Should().Be(StatusCodes.Status400BadRequest);
        problemDetails?.Extensions.Should().ContainKey("errors");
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

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Validation Error");
        problemDetails?.Status.Should().Be(StatusCodes.Status400BadRequest);
        problemDetails?.Extensions.Should().ContainKey("errors");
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

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Validation Error");
        problemDetails?.Status.Should().Be(StatusCodes.Status400BadRequest);
        problemDetails?.Extensions.Should().ContainKey("errors");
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

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Validation Error");
        problemDetails?.Status.Should().Be(StatusCodes.Status400BadRequest);
        problemDetails?.Extensions.Should().ContainKey("errors");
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

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails?.Title.Should().Be("Validation Error");
        problemDetails?.Status.Should().Be(StatusCodes.Status400BadRequest);
        problemDetails?.Extensions.Should().ContainKey("errors");
    }
}
