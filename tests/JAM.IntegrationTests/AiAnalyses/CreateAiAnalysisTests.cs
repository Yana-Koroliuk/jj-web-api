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
using System.Text.Json;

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

        var quotaUsageCount = await DbContext.AiAnalysisQuotaUsages
            .AsNoTracking()
            .CountAsync(x => x.UserId == Guid.Parse(TestConstants.TestUserId));
        Assert.Equal(1, quotaUsageCount);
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

    [Fact]
    public async Task Create_Should_ReturnForbidden_When_FreePlanDailyLimitReached()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Daily Limit Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "one");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "two");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "three");

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id, false);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Quota Exceeded", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status403Forbidden, problemDetails?.Status);
        Assert.Equal("QUOTA_EXCEEDED", GetExtensionValue(problemDetails!, "error"));
        Assert.False(string.IsNullOrWhiteSpace(problemDetails?.Detail));
    }

    [Fact]
    public async Task Create_Should_CreateAiAnalysis_When_PreviousAnalysesAreBeforeUtcDayWindow()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "UTC Reset Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "one");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "two");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "three");

        await DbContext.Database.ExecuteSqlRawAsync(
            "UPDATE [AiAnalyses] SET [CreatedOn] = DATEADD(day, -1, [CreatedOn]) WHERE [UserId] = {0}",
            Guid.Parse(TestConstants.TestUserId));
        await DbContext.Database.ExecuteSqlRawAsync(
            "UPDATE [AiAnalysisQuotaUsages] SET [CreatedOn] = DATEADD(day, -1, [CreatedOn]) WHERE [UserId] = {0}",
            Guid.Parse(TestConstants.TestUserId));

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id, false);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        Assert.True(createdId > 0);
    }

    [Fact]
    public async Task Create_Should_KeepDailyLimitReached_AfterDeletingAiAnalysis()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Delete Analysis Limit Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var one = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "one");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "two");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "three");

        var deleteResponse = await Client.DeleteAsync($"/api/ai-analyses/{one.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id, false);
        var createResponse = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.Forbidden, createResponse.StatusCode);
        var problem = await createResponse.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("QUOTA_EXCEEDED", GetExtensionValue(problem, "error"));
    }

    [Fact]
    public async Task Create_Should_KeepDailyLimitReached_AfterDeletingJournalItemWithAnalyses()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Delete Journal Item Limit Journal");
        var journalItemToDelete = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var remainingJournalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var persona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItemToDelete.Id, persona.Id, insights: "one");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItemToDelete.Id, persona.Id, insights: "two");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItemToDelete.Id, persona.Id, insights: "three");

        var deleteJournalItemResponse = await Client.DeleteAsync($"/api/journal-items/{journalItemToDelete.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteJournalItemResponse.StatusCode);

        var command = new CreateAiAnalysisCommand(remainingJournalItem.Id, persona.Id, false);
        var createResponse = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.Forbidden, createResponse.StatusCode);
        var problem = await createResponse.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("QUOTA_EXCEEDED", GetExtensionValue(problem, "error"));
    }

    [Fact]
    public async Task Create_Should_KeepDailyLimitReached_AfterDeletingAiPersonaWithAnalyses()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Delete Persona Limit Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var personaToDelete = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);
        var fallbackPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);

        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, personaToDelete.Id, insights: "one");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, personaToDelete.Id, insights: "two");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, personaToDelete.Id, insights: "three");

        var deletePersonaResponse = await Client.DeleteAsync($"/api/ai-personas/{personaToDelete.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deletePersonaResponse.StatusCode);

        var command = new CreateAiAnalysisCommand(journalItem.Id, fallbackPersona.Id, false);
        var createResponse = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.Forbidden, createResponse.StatusCode);
        var problem = await createResponse.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("QUOTA_EXCEEDED", GetExtensionValue(problem, "error"));
    }

    [Fact]
    public async Task Create_Should_ReturnValidationError_When_CommandIsInvalid_EvenWhenDailyLimitReached()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Validation Before Quota Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "one");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "two");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "three");

        var command = new CreateAiAnalysisCommand(-1, aiPersona.Id, false);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
    }

    private static string? GetExtensionValue(ProblemDetails problemDetails, string key)
    {
        if (!problemDetails.Extensions.TryGetValue(key, out var value) || value is null)
        {
            return null;
        }

        if (value is JsonElement element)
        {
            return element.ValueKind == JsonValueKind.String ? element.GetString() : element.ToString();
        }

        return value.ToString();
    }
}
