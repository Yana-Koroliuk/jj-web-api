using JAM.Domain.Abstractions;
using JAM.Domain.Abstractions.Constants;
using JAM.Domain.ActionItems;
using JAM.Domain.AiAnalyses;
using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;
using JAM.Domain.Journals;
using JAM.Domain.Stripe;
using JAM.Domain.Tags;
using JAM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JAM.IntegrationTests.Abstractions;

internal static class TestDataSeeder
{
    public static Guid TestUserGuid => Guid.Parse(TestConstants.TestUserId);

    public static async Task<Journal> AddJournalAsync(
        ApplicationDbContext dbContext,
        string name = "Journal",
        string? description = null,
        string color = "#FFFFFF",
        EntityStatus status = EntityStatus.Active)
    {
        var journal = new Journal
        {
            UserId = TestUserGuid,
            Name = name,
            Description = description,
            Color = color,
            Status = status
        };

        await dbContext.Journals.AddAsync(journal);
        await dbContext.SaveChangesAsync();
        return journal;
    }

    public static async Task<JournalItem> AddJournalItemAsync(
        ApplicationDbContext dbContext,
        int journalId,
        string contentPlain = "Journal item content",
        string contentJson = "{}",
        int? mood = null)
    {
        var journalItem = new JournalItem
        {
            UserId = TestUserGuid,
            JournalId = journalId,
            ContentPlain = contentPlain,
            ContentJson = contentJson,
            Mood = mood
        };

        await dbContext.JournalItems.AddAsync(journalItem);
        await dbContext.SaveChangesAsync();
        return journalItem;
    }

    public static async Task<Tag> AddTagAsync(
        ApplicationDbContext dbContext,
        string name = "Tag",
        string color = "#FFFFFF")
    {
        var tag = new Tag
        {
            UserId = TestUserGuid,
            Name = name,
            Color = color
        };

        await dbContext.Tags.AddAsync(tag);
        await dbContext.SaveChangesAsync();
        return tag;
    }

    public static async Task<AiPersona> AddAiPersonaAsync(
        ApplicationDbContext dbContext,
        string name = "Persona",
        string description = "Persona description",
        string? characteristics = "Calm",
        string? voiceProfile = null,
        string avatarSource = "icon:Bot",
        AiPersonaType type = AiPersonaType.Custom,
        AiPersonaVisibility visibility = AiPersonaVisibility.Private,
        EntityStatus status = EntityStatus.Active,
        Guid? userId = null)
    {
        var aiPersona = new AiPersona
        {
            UserId = userId ?? TestUserGuid,
            Name = name,
            Description = description,
            Characteristics = characteristics,
            VoiceProfile = voiceProfile,
            AvatarSource = avatarSource,
            Type = type,
            Visibility = visibility,
            Status = status
        };

        await dbContext.AiPersonas.AddAsync(aiPersona);
        await dbContext.SaveChangesAsync();
        return aiPersona;
    }

    public static async Task<AiAnalysis> AddAiAnalysisAsync(
        ApplicationDbContext dbContext,
        int journalItemId,
        int aiPersonaId,
        string insights = "Insights",
        bool isFavorite = false)
    {
        var resultJson = $$"""
            {
              "opening": "Reflective opening",
              "summary": "{{insights}}",
              "insights": [
                { "title": "Insight 1", "body": "Body 1", "emoji": "💡", "evidenceFromText": "Evidence 1" },
                { "title": "Insight 2", "body": "Body 2", "emoji": "🧠", "evidenceFromText": null }
              ],
              "recommendations": [
                { "title": "Recommendation 1", "body": "Action body." }
              ],
              "closing": "A grounded closing line.",
              "quote": "A short quote.",
              "mood": "reflective",
              "meta": {
                "generationStatus": "ready"
              }
            }
            """;

        var aiAnalysis = new AiAnalysis
        {
            UserId = TestUserGuid,
            JournalItemId = journalItemId,
            AiPersonaId = aiPersonaId,
            Snapshot = "Snapshot",
            ResultJson = resultJson,
            IsFavorite = isFavorite
        };

        await dbContext.AiAnalyses.AddAsync(aiAnalysis);
        await dbContext.AiAnalysisQuotaUsages.AddAsync(new AiAnalysisQuotaUsage
        {
            UserId = TestUserGuid
        });
        await dbContext.SaveChangesAsync();
        return aiAnalysis;
    }

    public static async Task<ActionItem> AddActionItemAsync(
        ApplicationDbContext dbContext,
        int journalItemId,
        int aiAnalysisId,
        int recommendationIndex,
        string content = "Action item content",
        bool isCompleted = false)
    {
        var actionItem = new ActionItem
        {
            UserId = TestUserGuid,
            JournalItemId = journalItemId,
            AiAnalysisId = aiAnalysisId,
            RecommendationIndex = recommendationIndex,
            Content = content,
            IsCompleted = isCompleted
        };

        await dbContext.ActionItems.AddAsync(actionItem);
        await dbContext.SaveChangesAsync();
        return actionItem;
    }

    public static async Task GrantProFeatureAsync(ApplicationDbContext dbContext)
    {
        var feature = await dbContext.Features.FirstOrDefaultAsync(x => x.Name == FeatureFlags.ProFeature);

        if (feature is null)
        {
            feature = new StripeFeature { Name = FeatureFlags.ProFeature };
            await dbContext.Features.AddAsync(feature);
            await dbContext.SaveChangesAsync();
        }

        var mapping = await dbContext.StripeMappings
            .Include(x => x.Features)
            .FirstOrDefaultAsync(x => x.UserId == TestUserGuid);

        if (mapping is null)
        {
            mapping = new StripeMapping
            {
                UserId = TestUserGuid,
                CustomerId = "cus_test",
                Features = [feature]
            };
            await dbContext.StripeMappings.AddAsync(mapping);
            await dbContext.SaveChangesAsync();
            return;
        }

        if (mapping.Features.All(x => x.Name != FeatureFlags.ProFeature))
        {
            mapping.Features.Add(feature);
            await dbContext.SaveChangesAsync();
        }
    }
}
