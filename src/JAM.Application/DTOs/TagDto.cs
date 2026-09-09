namespace JAM.Application.DTOs;

public record TagDto(
    int Id,
    string Name,
    string Color,
    DateTime CreatedOn,
    string CreatedBy,
    DateTime? ModifiedOn,
    string? ModifiedBy);
