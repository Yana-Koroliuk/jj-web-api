namespace JAM.Application.DTOs;

public record AiPersonaDto(
    int Id,
    string Name,
    string Description,
    string? Characteristics,
    string? VoiceProfile,
    string AvatarSource,
    int AdoptionCount,
    string Type,
    string Visibility,
    string Status,
    List<int> AiAnalysisIds,
    DateTimeOffset CreatedOn,
    string CreatedBy,
    DateTimeOffset? ModifiedOn,
    string? ModifiedBy);
