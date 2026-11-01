using JAM.Application.DTOs;
using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;
using JAM.IntegrationTests.Abstractions;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Users;

public class GetUserQuotasTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetQuotas_Should_ReturnExpectedSnapshot_ForFreeUser()
    {
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom, status: EntityStatus.Active);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype, status: EntityStatus.Active);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype, status: EntityStatus.Archived);

        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Quotas Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var persona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);

        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, persona.Id, insights: "insight");

        var response = await Client.GetAsync("/api/users/quotas");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var quotas = await response.Content.ReadFromJsonAsync<UserQuotasDto>();
        Assert.NotNull(quotas);

        Assert.False(quotas!.UserHasPro);
        Assert.Equal(3, quotas.AiPersona.ActiveTotal);
        Assert.Equal(1, quotas.AiPersona.ActiveCustom);
        Assert.Equal(3, quotas.AiPersona.TotalMax);
        Assert.Equal(1, quotas.AiPersona.CustomMax);
        Assert.True(quotas.AiPersona.ReachedTotalLimit);
        Assert.True(quotas.AiPersona.ReachedCustomLimit);

        Assert.Equal(1, quotas.AiAnalysis.UsedToday);
        Assert.Equal(3, quotas.AiAnalysis.PerDayMax);
        Assert.False(quotas.AiAnalysis.ReachedDailyLimit);
        Assert.True(quotas.AiAnalysis.ResetAtUtc > DateTimeOffset.UtcNow);

        Assert.Equal(0, quotas.UserPattern.UsedToday);
        Assert.Equal(3, quotas.UserPattern.PerDayMax);
        Assert.False(quotas.UserPattern.ReachedDailyLimit);
        Assert.True(quotas.UserPattern.ResetAtUtc > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task GetQuotas_Should_ReturnProStatus_WithoutBlockingFlags_When_UserHasPro()
    {
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom, status: EntityStatus.Active);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Custom, status: EntityStatus.Active);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype, status: EntityStatus.Active);
        await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype, status: EntityStatus.Active);

        var journal = await TestDataSeeder.AddJournalAsync(DbContext, name: "Pro Quotas Journal");
        var journalItem = await TestDataSeeder.AddJournalItemAsync(DbContext, journal.Id, contentPlain: Faker.Lorem.Paragraph());
        var persona = await TestDataSeeder.AddAiPersonaAsync(DbContext, type: AiPersonaType.Archetype);

        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, persona.Id, insights: "one");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, persona.Id, insights: "two");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, persona.Id, insights: "three");
        await TestDataSeeder.AddAiAnalysisAsync(DbContext, journalItem.Id, persona.Id, insights: "four");
        await TestDataSeeder.AddUserPatternQuotaUsageAsync(DbContext);
        await TestDataSeeder.AddUserPatternQuotaUsageAsync(DbContext);
        await TestDataSeeder.AddUserPatternQuotaUsageAsync(DbContext);
        await TestDataSeeder.AddUserPatternQuotaUsageAsync(DbContext);

        await TestDataSeeder.GrantProFeatureAsync(DbContext);

        var response = await Client.GetAsync("/api/users/quotas");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var quotas = await response.Content.ReadFromJsonAsync<UserQuotasDto>();
        Assert.NotNull(quotas);

        Assert.True(quotas!.UserHasPro);
        Assert.False(quotas.AiPersona.ReachedTotalLimit);
        Assert.False(quotas.AiPersona.ReachedCustomLimit);
        Assert.False(quotas.AiAnalysis.ReachedDailyLimit);
        Assert.Equal(4, quotas.UserPattern.UsedToday);
        Assert.False(quotas.UserPattern.ReachedDailyLimit);
    }

    [Fact]
    public async Task GetQuotas_Should_ReflectUserPatternUsageForToday()
    {
        await TestDataSeeder.AddUserPatternQuotaUsageAsync(DbContext);
        await TestDataSeeder.AddUserPatternQuotaUsageAsync(DbContext);
        await TestDataSeeder.AddUserPatternQuotaUsageAsync(DbContext);

        var response = await Client.GetAsync("/api/users/quotas");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var quotas = await response.Content.ReadFromJsonAsync<UserQuotasDto>();
        Assert.NotNull(quotas);
        Assert.Equal(3, quotas!.UserPattern.UsedToday);
        Assert.Equal(3, quotas.UserPattern.PerDayMax);
        Assert.True(quotas.UserPattern.ReachedDailyLimit);
        Assert.True(quotas.UserPattern.ResetAtUtc > DateTimeOffset.UtcNow);
    }
}
