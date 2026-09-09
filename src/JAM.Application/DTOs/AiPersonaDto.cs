namespace JAM.Application.DTOs;

public record AiPersonaDto(
    int Id,
    string Name,
    string Description,
    string? Characteristics,
    DateTime CreatedOn,
    string CreatedBy,
    DateTime? ModifiedOn,
    string? ModifiedBy);
