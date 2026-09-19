namespace JAM.Application.DTOs;

public record AiPersonaDto(
    int Id,
    string Name,
    string Description,
    string? Characteristics,
    string Status,
    List<int> AiAnalysisIds,
    DateTime CreatedOn,
    string CreatedBy,
    DateTime? ModifiedOn,
    string? ModifiedBy);
