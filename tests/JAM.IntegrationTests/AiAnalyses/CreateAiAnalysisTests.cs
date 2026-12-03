using JAM.Application.AiAnalyses.Create;
using JAM.Application.DTOs;
using JAM.Domain.AiAnalyses;
using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;
using JAM.Domain.Journals;
using JAM.Domain.UserPatterns;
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
    private const string InvalidPersistedResultJson = """
        {
          "opening": "Opening",
          "summary": "Summary",
          "insights": [],
          "closing": "Closing",
          "quote": null,
          "mood": "neutral"
        }
        """;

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

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var aiAnalysisId = await response.Content.ReadFromJsonAsync<int>();
        Assert.True(aiAnalysisId > 0);

        var createdAnalysis = await DbContext.AiAnalyses.AsNoTracking().FirstOrDefaultAsync(x => x.Id == aiAnalysisId);
        Assert.NotNull(createdAnalysis);
        Assert.Equal(command.JournalItemId, createdAnalysis?.JournalItemId);
        Assert.Equal(command.AiPersonaId, createdAnalysis?.AiPersonaId);
        Assert.False(string.IsNullOrEmpty(createdAnalysis?.ResultJson));
        Assert.NotNull(createdAnalysis?.ResultJson);

        var createdResult = ParseResult(createdAnalysis!.ResultJson);
        Assert.Equal(AiAnalysisResultStatus.Ready, createdAnalysis.ResultStatus);
        AssertNoMeta(createdResult);
        AssertHasEvidenceInsight(createdResult);

        var quotaUsageCount = await DbContext.AiAnalysisQuotaUsages
            .AsNoTracking()
            .CountAsync(x => x.UserId == Guid.Parse(TestConstants.TestUserId));
        Assert.Equal(1, quotaUsageCount);
    }

    [Fact]
    public async Task Create_Should_PersistAnalysisReadableThroughStrictQueries()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Roundtrip Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var response = await Client.PostAsJsonAsync(
            "/api/ai-analyses",
            new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();

        var getByIdResponse = await Client.GetAsync($"/api/ai-analyses/{createdId}");
        Assert.Equal(HttpStatusCode.OK, getByIdResponse.StatusCode);

        var getAllResponse = await Client.GetAsync("/api/ai-analyses");
        Assert.Equal(HttpStatusCode.OK, getAllResponse.StatusCode);

        var byId = await getByIdResponse.Content.ReadFromJsonAsync<AiAnalysisDto>();
        var all = await getAllResponse.Content.ReadFromJsonAsync<List<AiAnalysisDto>>();

        Assert.NotNull(byId);
        Assert.NotNull(all);
        Assert.Equal(createdId, byId!.Id);
        Assert.Equal(AiAnalysisResultStatus.Ready.ToString(), byId.ResultStatus);
        Assert.Contains(all!, x => x.Id == createdId && x.ResultStatus == AiAnalysisResultStatus.Ready.ToString());
    }

    [Fact]
    public async Task Database_Should_RejectAiAnalysis_When_ResultJsonIsNotValidJson()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Invalid Json Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: "Entry");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        await DbContext.AiAnalyses.AddAsync(new JAM.Domain.AiAnalyses.AiAnalysis
        {
            JournalItemId = journalItem.Id,
            AiPersonaId = aiPersona.Id,
            UserId = Guid.Parse(TestConstants.TestUserId),
            ResultStatus = AiAnalysisResultStatus.Ready,
            Snapshot = journalItem.ContentPlain,
            ResultJson = "{ malformed"
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => DbContext.SaveChangesAsync());
    }

    [Fact]
    public async Task Create_Should_NotCreateUserPatterns_When_JournalContentContainsPatternMarkers()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Pattern Memory Journal");
        await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns every morning");
        var currentEntry = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "deadline backlog pressure hesitation planning loop returns again tonight. [FORCE_PATTERN_VALID]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var response = await Client.PostAsJsonAsync(
            "/api/ai-analyses",
            new CreateAiAnalysisCommand(currentEntry.Id, aiPersona.Id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var createdAnalysis = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        var createdResult = ParseResult(createdAnalysis.ResultJson);
        AssertNoMeta(createdResult);
        Assert.Equal(0, await DbContext.UserPatterns.AsNoTracking().CountAsync());
        Assert.Equal(0, await DbContext.UserPatternEvidence.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task Create_Should_IncludeTopActiveUserPatterns_InAnalysisPrompt()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Pattern Prompt Journal");
        var currentEntry = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "A focused entry that should still ignore stored patterns in the analysis prompt.");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);
        var mostRecentPattern = await TestDataSeeder.AddUserPatternAsync(DbContext, title: "Pressure avoidance loop", status: UserPatternStatus.Active);
        var secondPattern = await TestDataSeeder.AddUserPatternAsync(DbContext, title: "Meeting overcommit loop", status: UserPatternStatus.Active);
        var thirdPattern = await TestDataSeeder.AddUserPatternAsync(DbContext, title: "Late-night context switching", status: UserPatternStatus.Active);
        var olderPattern = await TestDataSeeder.AddUserPatternAsync(DbContext, title: "Morning planning drift", status: UserPatternStatus.Active);
        var archivedPattern = await TestDataSeeder.AddUserPatternAsync(DbContext, title: "Archived pattern", status: UserPatternStatus.Archived);

        var now = DateTimeOffset.UtcNow;
        mostRecentPattern.LastSeenOn = now;
        secondPattern.LastSeenOn = now.AddMinutes(-1);
        thirdPattern.LastSeenOn = now.AddMinutes(-2);
        olderPattern.LastSeenOn = now.AddMinutes(-3);
        archivedPattern.LastSeenOn = now.AddMinutes(1);
        await DbContext.SaveChangesAsync();

        string? capturedPrompt = null;
        FakeChatClient.OnAnalysisPromptBuilt = prompt => capturedPrompt = prompt;

        try
        {
            var response = await Client.PostAsJsonAsync(
                "/api/ai-analyses",
                new CreateAiAnalysisCommand(currentEntry.Id, aiPersona.Id));

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        finally
        {
            FakeChatClient.OnAnalysisPromptBuilt = null;
        }

        Assert.NotNull(capturedPrompt);
        Assert.Contains("## Retrieved User Patterns", capturedPrompt, StringComparison.Ordinal);
        Assert.Contains("Pressure avoidance loop", capturedPrompt, StringComparison.Ordinal);
        Assert.Contains("Meeting overcommit loop", capturedPrompt, StringComparison.Ordinal);
        Assert.Contains("Late-night context switching", capturedPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Morning planning drift", capturedPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Archived pattern", capturedPrompt, StringComparison.Ordinal);
        Assert.Contains("Insights must be distinct and mostly about the current journal item.", capturedPrompt, StringComparison.Ordinal);
        Assert.Contains("Use retrieved journal context and known user patterns only as secondary context.", capturedPrompt, StringComparison.Ordinal);
        Assert.Contains("## Internal Analysis Guidance", capturedPrompt, StringComparison.Ordinal);
        Assert.Contains("Return 1 to 4 insights.", capturedPrompt, StringComparison.Ordinal);
        Assert.Contains("Return 1 to 4 recommendations.", capturedPrompt, StringComparison.Ordinal);
        Assert.Contains("If any returned insights are too similar, rewrite them until they are materially distinct.", capturedPrompt, StringComparison.Ordinal);
        Assert.Contains("If any returned recommendations are too similar, rewrite them until they are materially distinct.", capturedPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Create_Should_UseCurrentJournalBiasedRagContext_InAnalysisPrompt()
    {
        var currentJournal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Work Journal");
        var otherJournal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Health Journal");

        for (var i = 0; i < 10; i++)
        {
            await TestDataSeeder.AddJournalItemAsync(
                DbContext,
                currentJournal.Id,
                contentPlain: $"deadline backlog focus loop same journal evidence {i}");
        }

        for (var i = 0; i < 5; i++)
        {
            await TestDataSeeder.AddJournalItemAsync(
                DbContext,
                otherJournal.Id,
                contentPlain: $"deadline backlog focus loop other journal evidence {i}");
        }

        var currentEntry = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            currentJournal.Id,
            contentPlain: "deadline backlog focus loop current entry asks for analysis");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        string? capturedPrompt = null;
        FakeChatClient.OnAnalysisPromptBuilt = prompt => capturedPrompt = prompt;

        try
        {
            var response = await Client.PostAsJsonAsync(
                "/api/ai-analyses",
                new CreateAiAnalysisCommand(currentEntry.Id, aiPersona.Id));

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        finally
        {
            FakeChatClient.OnAnalysisPromptBuilt = null;
        }

        Assert.NotNull(capturedPrompt);
        Assert.Contains("Retrieval Mode: azure-ai-search-rag", capturedPrompt, StringComparison.Ordinal);

        var currentJournalSection = SliceBetween(capturedPrompt!, "Current Journal Matches:", "Other Journal Matches:");
        var otherJournalSection = SliceBetween(capturedPrompt!, "Other Journal Matches:", "## Internal Analysis Guidance");

        Assert.Equal(8, CountOccurrences(currentJournalSection, "- Journal Item Id:"));
        Assert.Equal(2, CountOccurrences(otherJournalSection, "- Journal Item Id:"));
        Assert.DoesNotContain($"- Journal Item Id: {currentEntry.Id}", currentJournalSection, StringComparison.Ordinal);
        Assert.Contains($"Journal Id: {currentJournal.Id}", currentJournalSection, StringComparison.Ordinal);
        Assert.Contains($"Journal Id: {otherJournal.Id}", otherJournalSection, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Create_Should_RetryAndPersistStructuredResult_When_FirstResponseIsMalformed()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Retry Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "Today felt intense. [FORCE_INVALID_JSON_ONCE_THEN_VALID]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);

        var result = ParseResult(created.ResultJson);
        AssertStructuredResultShape(result);
        AssertHasEvidenceInsight(result);
        AssertNoMeta(result);
    }

    [Fact]
    public async Task Create_Should_UseFallback_When_ResponseIsAlwaysMalformed()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Fallback Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "I am stuck today. [FORCE_INVALID_JSON_ALWAYS]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        var result = ParseResult(created.ResultJson);
        var quotaUsageCount = await DbContext.AiAnalysisQuotaUsages
            .AsNoTracking()
            .CountAsync(x => x.UserId == Guid.Parse(TestConstants.TestUserId));

        AssertEmptyResult(result);
        AssertNoMeta(result);
        Assert.Equal(0, quotaUsageCount);
    }

    [Fact]
    public async Task Create_Should_UseFallback_When_ResponseIsEmpty()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Empty Response Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "Unsure what to do next. [FORCE_EMPTY_RESPONSE_ALWAYS]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        var result = ParseResult(created.ResultJson);

        AssertEmptyResult(result);
        AssertNoMeta(result);
    }

    [Fact]
    public async Task Create_Should_ProduceInspiredStyleResult_When_PersonaTypeIsInspired()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Inspired Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "I have too many priorities and I need focus.");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            name: "Steve Jobs",
            type: AiPersonaType.Inspired,
            voiceProfile: "Visionary, direct and design-obsessed.");

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        var result = ParseResult(created.ResultJson);

        Assert.Equal("challenging", result.GetProperty("mood").GetString());
        Assert.Contains("Great work is a thousand small refusals", result.GetProperty("quote").GetString(), StringComparison.Ordinal);
        AssertHasEvidenceInsight(result);
        AssertNoMeta(result);
    }

    [Fact]
    public async Task Create_Should_UseFallback_When_EvidenceIsGenericAndNotAnchored()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Generic Evidence Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "Я відчуваю тиск через дедлайн і відкладаю важливе рішення. [FORCE_GENERIC_EVIDENCE]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        var result = ParseResult(created.ResultJson);

        Assert.Equal(AiAnalysisResultStatus.Fallback, created.ResultStatus);
        AssertEmptyResult(result);
        AssertNoMeta(result);
    }

    [Fact]
    public async Task Create_Should_UseFallback_When_EvidenceIsMissing()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Missing Evidence Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "I am avoiding an important decision and delaying communication. [FORCE_MISSING_EVIDENCE]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        var result = ParseResult(created.ResultJson);

        Assert.Equal(AiAnalysisResultStatus.Fallback, created.ResultStatus);
        AssertEmptyResult(result);
        AssertNoMeta(result);
    }

    [Fact]
    public async Task Create_Should_CreateFullResult_When_EvidenceIsStrongParaphrase()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Paraphrase Evidence Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "Today I missed two deadlines and avoided opening the task board because it felt overwhelming. [FORCE_PARAPHRASE_EVIDENCE]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        var result = ParseResult(created.ResultJson);

        Assert.True(result.TryGetProperty("opening", out var opening) && !string.IsNullOrWhiteSpace(opening.GetString()));
        AssertHasEvidenceInsight(result);
        AssertNoMeta(result);
    }

    [Fact]
    public async Task Create_Should_UseFallback_When_ModelReturnsLegacyRecommendationShape()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Legacy Recommendation Shape Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "Today I missed two deadlines and avoided opening the task board because it felt overwhelming. [FORCE_LEGACY_RECOMMENDATION_SHAPE]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        Assert.Equal(AiAnalysisResultStatus.Fallback, created.ResultStatus);
        AssertEmptyResult(ParseResult(created.ResultJson));
    }

    [Fact]
    public async Task Create_Should_UseFallback_When_ModelWrapsResponseInCodeFence()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Markdown Wrapped Response Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "Today I missed two deadlines and avoided opening the task board because it felt overwhelming. [FORCE_MARKDOWN_WRAPPED_JSON]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        Assert.Equal(AiAnalysisResultStatus.Fallback, created.ResultStatus);
        AssertEmptyResult(ParseResult(created.ResultJson));
    }

    [Fact]
    public async Task Create_Should_CreateFullResult_When_JournalItemIsVeryShort()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Short Entry Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "Hello [FORCE_SHORT_ENTRY_PARAPHRASE]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        var result = ParseResult(created.ResultJson);

        Assert.Equal(AiAnalysisResultStatus.Ready, created.ResultStatus);
        AssertHasEvidenceInsight(result);
        AssertNoMeta(result);
    }

    [Fact]
    public async Task Create_Should_CreateFullResult_When_EvidenceIsAnchoredInMultilingualEntry()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Multilingual Evidence Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "Dziś czuję napięcie przed rozmową z zespołem i odkładam decyzję. [FORCE_MULTILINGUAL_EVIDENCE]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        var result = ParseResult(created.ResultJson);

        AssertHasEvidenceInsight(result);
        AssertNoMeta(result);
    }

    [Fact]
    public async Task Create_Should_UseFallback_When_InsightsAreDuplicated()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Duplicate Insights Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "I keep circling the same stressful decision. [FORCE_DUPLICATE_INSIGHTS]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);

        Assert.Equal(AiAnalysisResultStatus.Fallback, created.ResultStatus);
        AssertEmptyResult(ParseResult(created.ResultJson));
    }

    [Fact]
    public async Task Create_Should_UseFallback_When_RecommendationTasksAreDuplicated()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Duplicate Recommendations Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "I keep circling the same stressful decision. [FORCE_DUPLICATE_RECOMMENDATIONS]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);

        Assert.Equal(AiAnalysisResultStatus.Fallback, created.ResultStatus);
        AssertEmptyResult(ParseResult(created.ResultJson));
    }

    [Fact]
    public async Task Create_Should_CreateFullResult_When_OnlyOneRecommendationIsReturned()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Single Recommendation Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "I keep circling the same stressful decision. [FORCE_SINGLE_RECOMMENDATION]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        var result = ParseResult(created.ResultJson);

        Assert.Equal(AiAnalysisResultStatus.Ready, created.ResultStatus);
        AssertStructuredResultShape(result);
        AssertHasEvidenceInsight(result);
        AssertNoMeta(result);
    }

    [Fact]
    public async Task Create_Should_CreateFullResult_When_OnlyOneInsightIsReturned()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Single Insight Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "I keep circling the same stressful decision. [FORCE_SINGLE_INSIGHT]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        var result = ParseResult(created.ResultJson);

        Assert.Equal(AiAnalysisResultStatus.Ready, created.ResultStatus);
        AssertStructuredResultShape(result);
        AssertHasEvidenceInsight(result);
        AssertNoMeta(result);
    }

    [Fact]
    public async Task Create_Should_CreateFullResult_When_FourInsightsAndRecommendationsAreReturned()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Four Results Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "I feel stuck between pressure and avoidance. [FORCE_FOUR_INSIGHTS_AND_RECOMMENDATIONS]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        var result = ParseResult(created.ResultJson);

        Assert.Equal(AiAnalysisResultStatus.Ready, created.ResultStatus);
        Assert.Equal(4, result.GetProperty("insights").GetArrayLength());
        Assert.Equal(4, result.GetProperty("recommendations").GetArrayLength());
        AssertStructuredResultShape(result);
        AssertHasEvidenceInsight(result);
        AssertNoMeta(result);
    }

    [Fact]
    public async Task Create_Should_CreateFullResult_When_RecommendationTaskUsesWeakPhrasing()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Weak Recommendation Task Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "I keep circling the same stressful decision. [FORCE_RECOMMENDATION_WEAK_TASK]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        var result = ParseResult(created.ResultJson);

        Assert.Equal(AiAnalysisResultStatus.Ready, created.ResultStatus);
        AssertHasEvidenceInsight(result);
        AssertNoMeta(result);
    }

    [Fact]
    public async Task Create_Should_UseFallback_When_NoInsightsAreReturned()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "No Insights Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "I keep circling the same stressful decision. [FORCE_NO_INSIGHTS]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);

        Assert.Equal(AiAnalysisResultStatus.Fallback, created.ResultStatus);
        AssertEmptyResult(ParseResult(created.ResultJson));
    }

    [Fact]
    public async Task Create_Should_UseFallback_When_NoRecommendationsAreReturned()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "No Recommendations Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "I keep circling the same stressful decision. [FORCE_NO_RECOMMENDATIONS]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);

        Assert.Equal(AiAnalysisResultStatus.Fallback, created.ResultStatus);
        AssertEmptyResult(ParseResult(created.ResultJson));
    }

    [Fact]
    public async Task Create_Should_UseFallback_When_MoreThanFourInsightsAreReturned()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Too Many Insights Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "I keep circling the same stressful decision. [FORCE_TOO_MANY_INSIGHTS]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);

        Assert.Equal(AiAnalysisResultStatus.Fallback, created.ResultStatus);
        AssertEmptyResult(ParseResult(created.ResultJson));
    }

    [Fact]
    public async Task Create_Should_UseFallback_When_MoreThanFourRecommendationsAreReturned()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Too Many Recommendations Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "I keep circling the same stressful decision. [FORCE_TOO_MANY_RECOMMENDATIONS]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);

        Assert.Equal(AiAnalysisResultStatus.Fallback, created.ResultStatus);
        AssertEmptyResult(ParseResult(created.ResultJson));
    }

    [Fact]
    public async Task Create_Should_PreserveSpaces_When_ProviderStreamSplitsNearNumberBoundary()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Stream Split Boundary Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "Hi [FORCE_STREAM_SPLIT_WORD_BOUNDARY]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        var result = ParseResult(created.ResultJson);
        var firstRecommendationTask = result
            .GetProperty("recommendations")[0]
            .GetProperty("task")
            .GetString();

        Assert.Equal(AiAnalysisResultStatus.Ready, created.ResultStatus);
        Assert.Equal(
            "Begin a 2-minute daily journaling practice starting with a simple 'Hi' line",
            firstRecommendationTask);
        Assert.DoesNotContain("a2-minute", firstRecommendationTask, StringComparison.Ordinal);
        AssertNoMeta(result);
    }

    [Fact]
    public async Task Create_Should_UseFallback_When_ProviderThrows()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Provider Exception Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "This should trigger provider error. [FORCE_PROVIDER_EXCEPTION]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var created = await DbContext.AiAnalyses.AsNoTracking().SingleAsync(x => x.Id == createdId);
        var result = ParseResult(created.ResultJson);
        var quotaUsageCount = await DbContext.AiAnalysisQuotaUsages
            .AsNoTracking()
            .CountAsync(x => x.UserId == Guid.Parse(TestConstants.TestUserId));

        AssertEmptyResult(result);
        AssertNoMeta(result);
        Assert.Equal(0, quotaUsageCount);
    }

    [Fact]
    public async Task Create_Should_NotMarkLimitedAnalysisAsFavorite_When_NewAnalysisIsLimited()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Limited Favorite Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "This should trigger provider error. [FORCE_PROVIDER_EXCEPTION]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var analyses = await DbContext.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == journalItem.Id && x.AiPersonaId == aiPersona.Id)
            .ToListAsync();

        Assert.Single(analyses);
        Assert.Equal(createdId, analyses[0].Id);
        Assert.False(analyses[0].IsFavorite);
        Assert.DoesNotContain(analyses, x => x.IsFavorite);
    }

    [Fact]
    public async Task Create_Should_RemoveOlderLimitedAnalyses_When_NewAnalysisIsLimited()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Limited Cleanup Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "This should trigger provider error. [FORCE_PROVIDER_EXCEPTION]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);
        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);

        var firstResponse = await Client.PostAsJsonAsync("/api/ai-analyses", command);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var firstCreatedId = await firstResponse.Content.ReadFromJsonAsync<int>();

        var secondResponse = await Client.PostAsJsonAsync("/api/ai-analyses", command);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        var secondCreatedId = await secondResponse.Content.ReadFromJsonAsync<int>();
        Assert.NotEqual(firstCreatedId, secondCreatedId);

        var analyses = await DbContext.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == journalItem.Id && x.AiPersonaId == aiPersona.Id)
            .ToListAsync();

        Assert.Single(analyses);
        Assert.Equal(secondCreatedId, analyses[0].Id);
        Assert.Equal(AiAnalysisResultStatus.Fallback, analyses[0].ResultStatus);
        AssertNoMeta(ParseResult(analyses[0].ResultJson));
    }

    [Fact]
    public async Task Create_Should_RemoveOlderLimitedAnalyses_When_NewAnalysisIsReady()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Ready Cleanup Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "Today felt calm and focused.");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        await DbContext.AiAnalyses.AddAsync(new JAM.Domain.AiAnalyses.AiAnalysis
        {
            JournalItemId = journalItem.Id,
            AiPersonaId = aiPersona.Id,
            UserId = Guid.Parse(TestConstants.TestUserId),
            ResultStatus = AiAnalysisResultStatus.Fallback,
            Snapshot = journalItem.ContentPlain,
            IsFavorite = true,
            ResultJson = """
                {
                  "opening": "",
                  "summary": "",
                  "insights": [],
                  "recommendations": [],
                  "closing": "",
                  "quote": null,
                  "mood": "neutral"
                }
                """
        });
        await DbContext.SaveChangesAsync();

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var analyses = await DbContext.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == journalItem.Id && x.AiPersonaId == aiPersona.Id)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.Single(analyses);
        Assert.Equal(createdId, analyses[0].Id);
        Assert.True(analyses[0].IsFavorite);
        Assert.Equal(AiAnalysisResultStatus.Ready, analyses[0].ResultStatus);
        AssertNoMeta(ParseResult(analyses[0].ResultJson));
    }

    [Fact]
    public async Task Create_Should_CreateAnalysis_When_ExistingRelatedAnalysisPayloadIsMalformed()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Malformed Existing Analysis Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "Today felt calm and focused.");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        await DbContext.AiAnalyses.AddAsync(new JAM.Domain.AiAnalyses.AiAnalysis
        {
            JournalItemId = journalItem.Id,
            AiPersonaId = aiPersona.Id,
            UserId = Guid.Parse(TestConstants.TestUserId),
            ResultStatus = AiAnalysisResultStatus.Ready,
            Snapshot = journalItem.ContentPlain,
            ResultJson = InvalidPersistedResultJson
        });
        await DbContext.SaveChangesAsync();

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var analyses = await DbContext.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == journalItem.Id && x.AiPersonaId == aiPersona.Id)
            .ToListAsync();
        Assert.Equal(2, analyses.Count);

        var quotaUsageCount = await DbContext.AiAnalysisQuotaUsages
            .AsNoTracking()
            .CountAsync(x => x.UserId == Guid.Parse(TestConstants.TestUserId));
        Assert.Equal(1, quotaUsageCount);
    }

    [Fact]
    public async Task Create_Should_NotPersistAnalysisOrQuota_When_RequestIsCanceled()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Canceled Request Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(
            DbContext,
            journal.Id,
            contentPlain: "I need to slow down and prioritize. [FORCE_SLOW_STREAM_FOR_CANCELLATION]");
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);

        using var cancellationSource = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Client.PostAsJsonAsync("/api/ai-analyses", command, cancellationSource.Token));

        var userId = Guid.Parse(TestConstants.TestUserId);

        var createdAnalysesCount = await DbContext.AiAnalyses
            .AsNoTracking()
            .CountAsync(x => x.UserId == userId && x.JournalItemId == journalItem.Id && x.AiPersonaId == aiPersona.Id);
        Assert.Equal(0, createdAnalysesCount);

        var quotaUsageCount = await DbContext.AiAnalysisQuotaUsages
            .AsNoTracking()
            .CountAsync(x => x.UserId == userId);
        Assert.Equal(0, quotaUsageCount);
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

        var command = new CreateAiAnalysisCommand(journalItem.Id, int.MaxValue);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails?.Status);
    }

    [Fact]
    public async Task Create_Should_ReturnNotFound_When_AiPersonaIsOwnedByAnotherUser()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Shared Persona Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            type: AiPersonaType.Custom,
            visibility: AiPersonaVisibility.Public,
            status: EntityStatus.Active,
            userId: Guid.NewGuid());

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails?.Status);
        Assert.Equal($"AiPersona with ID '{aiPersona.Id}' is not found.", problemDetails?.Detail);
    }

    [Fact]
    public async Task Create_Should_ReturnNotFound_When_AiPersonaIsPrivateAndOwnedByAnotherUser()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Private Persona Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            type: AiPersonaType.Custom,
            visibility: AiPersonaVisibility.Private,
            userId: Guid.NewGuid());

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Not Found", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetails?.Status);
        Assert.Equal($"AiPersona with ID '{aiPersona.Id}' is not found.", problemDetails?.Detail);
    }

    [Fact]
    public async Task Create_Should_ReturnBadRequest_When_AiPersonaIsArchived()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Archived Persona Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(
            DbContext,
            type: AiPersonaType.Custom,
            visibility: AiPersonaVisibility.Private,
            status: EntityStatus.Archived,
            userId: TestDataSeeder.TestUserGuid);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Bad Request", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
        Assert.Equal("Only active personas can be used for analysis.", problemDetails?.Detail);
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

        var command = new CreateAiAnalysisCommand(int.MaxValue, aiPersona.Id);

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

        var command = new CreateAiAnalysisCommand(-1, aiPersona.Id);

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

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);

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

        var command = new CreateAiAnalysisCommand(journalItem.Id, -1);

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

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);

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

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);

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

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);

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

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        Assert.True(createdId > 0);
    }

    [Fact]
    public async Task Create_Should_KeepDailyLimitReached_AfterRemovingAiAnalysisDirectly()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Delete Analysis Limit Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var one = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "one");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "two");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "three");

        DbContext.AiAnalyses.Remove(one);
        await DbContext.SaveChangesAsync();

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);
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

        var command = new CreateAiAnalysisCommand(remainingJournalItem.Id, persona.Id);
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

        var command = new CreateAiAnalysisCommand(journalItem.Id, fallbackPersona.Id);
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

        var command = new CreateAiAnalysisCommand(-1, aiPersona.Id);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problemDetails);
        Assert.Equal("Validation Error", problemDetails?.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problemDetails?.Status);
    }

    [Fact]
    public async Task Create_Should_ReplaceExistingReadyFavorite_When_NewAnalysisIsCreated()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Favorite Reset Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        var originalFavorite = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "favorite", isFavorite: true);
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "secondary");

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var analyses = await DbContext.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == journalItem.Id)
            .ToListAsync();

        var favoriteAnalyses = analyses.Where(x => x.IsFavorite).ToList();
        Assert.Single(favoriteAnalyses);
        Assert.Equal(createdId, favoriteAnalyses[0].Id);
        Assert.Contains(analyses, x => x.Id == originalFavorite.Id && !x.IsFavorite);
    }

    [Fact]
    public async Task Create_Should_ReplaceExistingFavorite_AcrossPersonas_When_NewAnalysisIsCreated()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Favorite Preserve Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var existingFavoritePersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);
        var newAnalysisPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);

        var originalFavorite = await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, existingFavoritePersona.Id, insights: "favorite", isFavorite: true);

        var command = new CreateAiAnalysisCommand(journalItem.Id, newAnalysisPersona.Id);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var analyses = await DbContext.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == journalItem.Id)
            .ToListAsync();

        var favoriteAnalyses = analyses.Where(x => x.IsFavorite).ToList();
        Assert.Single(favoriteAnalyses);
        Assert.Equal(createdId, favoriteAnalyses[0].Id);
        Assert.Contains(analyses, x => x.Id == originalFavorite.Id && !x.IsFavorite);
    }

    [Fact]
    public async Task Create_Should_PromoteNewAnalysis_When_NoFavoriteExists()
    {
        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Favorite Promote Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var aiPersona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom);

        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "first");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, aiPersona.Id, insights: "second");

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);

        var response = await Client.PostAsJsonAsync("/api/ai-analyses", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdId = await response.Content.ReadFromJsonAsync<int>();
        var analyses = await DbContext.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == journalItem.Id)
            .ToListAsync();

        var favoriteAnalyses = analyses.Where(x => x.IsFavorite).ToList();
        Assert.Single(favoriteAnalyses);
        Assert.Equal(createdId, favoriteAnalyses[0].Id);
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

    private static int CountOccurrences(string value, string token)
    {
        var count = 0;
        var index = 0;

        while ((index = value.IndexOf(token, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += token.Length;
        }

        return count;
    }

    private static string SliceBetween(string value, string start, string end)
    {
        var startIndex = value.IndexOf(start, StringComparison.Ordinal);
        Assert.True(startIndex >= 0, $"Could not find section start '{start}'.");

        var contentStart = startIndex + start.Length;
        var endIndex = value.IndexOf(end, contentStart, StringComparison.Ordinal);
        Assert.True(endIndex >= 0, $"Could not find section end '{end}'.");

        return value[contentStart..endIndex];
    }

    private static JsonElement ParseResult(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static void AssertHasEvidenceInsight(JsonElement result)
    {
        Assert.True(result.TryGetProperty("insights", out var insights));
        Assert.True(insights.ValueKind == JsonValueKind.Array);

        var hasEvidence = insights
            .EnumerateArray()
            .Any(insight =>
                insight.TryGetProperty("evidenceFromText", out var evidence) &&
                evidence.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(evidence.GetString()));

        Assert.True(hasEvidence);
    }

    private static void AssertStructuredResultShape(JsonElement result)
    {
        Assert.True(result.TryGetProperty("opening", out var opening) && !string.IsNullOrWhiteSpace(opening.GetString()));
        Assert.True(result.TryGetProperty("summary", out var summary) && !string.IsNullOrWhiteSpace(summary.GetString()));
        Assert.True(result.TryGetProperty("insights", out var insights));
        Assert.InRange(insights.GetArrayLength(), 1, 4);
        Assert.All(
            insights.EnumerateArray().ToList(),
            insight =>
            {
                Assert.True(insight.TryGetProperty("title", out var title) && !string.IsNullOrWhiteSpace(title.GetString()));
                Assert.True(insight.TryGetProperty("body", out var body) && !string.IsNullOrWhiteSpace(body.GetString()));
            });
        Assert.True(result.TryGetProperty("recommendations", out var recommendations));
        Assert.InRange(recommendations.GetArrayLength(), 1, 4);
        Assert.All(
            recommendations.EnumerateArray().ToList(),
            recommendation =>
            {
                Assert.True(recommendation.TryGetProperty("task", out var task) && !string.IsNullOrWhiteSpace(task.GetString()));
                Assert.True(recommendation.TryGetProperty("why", out var why) && !string.IsNullOrWhiteSpace(why.GetString()));
                Assert.False(recommendation.TryGetProperty("sourceInsightIndex", out _));
            });
        Assert.True(result.TryGetProperty("mood", out var mood) && !string.IsNullOrWhiteSpace(mood.GetString()));
    }

    private static void AssertEmptyResult(JsonElement result)
    {
        Assert.Equal(string.Empty, result.GetProperty("opening").GetString());
        Assert.Equal(string.Empty, result.GetProperty("summary").GetString());
        Assert.Equal(string.Empty, result.GetProperty("closing").GetString());
        Assert.Equal(JsonValueKind.Array, result.GetProperty("insights").ValueKind);
        Assert.Equal(0, result.GetProperty("insights").GetArrayLength());
        Assert.Equal(JsonValueKind.Array, result.GetProperty("recommendations").ValueKind);
        Assert.Equal(0, result.GetProperty("recommendations").GetArrayLength());
        if (result.TryGetProperty("quote", out var quote))
        {
            Assert.Equal(JsonValueKind.Null, quote.ValueKind);
        }
        Assert.Equal("neutral", result.GetProperty("mood").GetString());
    }

    private static void AssertNoMeta(JsonElement result)
    {
        Assert.False(result.TryGetProperty("meta", out _));
    }
}
