namespace JAM.Application.Abstractions.Quotas;

public sealed record AiPersonaQuotaSnapshot(
    int ActiveTotal,
    int ActiveCustom,
    int TotalMax,
    int CustomMax,
    bool ReachedTotalLimit,
    bool ReachedCustomLimit);

public sealed record AiAnalysisQuotaSnapshot(
    int UsedToday,
    int PerDayMax,
    bool ReachedDailyLimit,
    DateTimeOffset ResetAtUtc);

public sealed record UserPatternQuotaSnapshot(
    int UsedToday,
    int PerDayMax,
    bool ReachedDailyLimit,
    DateTimeOffset ResetAtUtc);

public sealed record UserQuotaSnapshot(
    bool UserHasPro,
    AiPersonaQuotaSnapshot AiPersona,
    AiAnalysisQuotaSnapshot AiAnalysis,
    UserPatternQuotaSnapshot UserPattern);
