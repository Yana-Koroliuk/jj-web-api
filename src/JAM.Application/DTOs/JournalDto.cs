namespace JAM.Application.DTOs;

public record JournalDto(
    int Id,
    string Name,
    DateTime CreatedOn,
    string CreatedBy,
    DateTime? ModifiedOn,
    string? ModifiedBy);
