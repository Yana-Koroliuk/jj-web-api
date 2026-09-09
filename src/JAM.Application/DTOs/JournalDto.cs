namespace JAM.Application.DTOs;

public record JournalDto(
    int Id,
    string Name,
    string Color,
    List<int> JournalItemIds,
    DateTime CreatedOn,
    string CreatedBy,
    DateTime? ModifiedOn,
    string? ModifiedBy);
