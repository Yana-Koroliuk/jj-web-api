namespace JAM.Application.DTOs;

public record JournalDto(
    int Id,
    string Name,
    string? Description,
    string Color,
    bool IsFavorite,
    List<int> JournalItemIds,
    List<int> TagIds,
    int Streak,
    DateTime CreatedOn,
    string CreatedBy,
    DateTime? ModifiedOn,
    string? ModifiedBy);
