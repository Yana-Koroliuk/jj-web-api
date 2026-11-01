namespace JAM.Application.DTOs;

public record AiPersonaQuotasDto(
    int ActiveTotal,
    int ActiveCustom,
    int TotalMax,
    int CustomMax,
    bool ReachedTotalLimit,
    bool ReachedCustomLimit);

public record AiAnalysisQuotasDto(
    int UsedToday,
    int PerDayMax,
    bool ReachedDailyLimit,
    DateTimeOffset ResetAtUtc);

public record UserPatternQuotasDto(
    int UsedToday,
    int PerDayMax,
    bool ReachedDailyLimit,
    DateTimeOffset ResetAtUtc);

public record UserQuotasDto(
    bool UserHasPro,
    AiPersonaQuotasDto AiPersona,
    AiAnalysisQuotasDto AiAnalysis,
    UserPatternQuotasDto UserPattern);
