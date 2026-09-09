namespace JAM.Application.DTOs;

public record AiAnalysisDto(
    int Id,
    int JournalItemId,
    int AiPersonaId,
    string Insights,
    DateTime CreatedOn,
    string CreatedBy,
    DateTime? ModifiedOn,
    string? ModifiedBy);
