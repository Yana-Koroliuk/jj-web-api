namespace JAM.Application.DTOs;

public record JournalDto(
    int Id,
    string Name,
    string? Description,
    string Color,
    bool IsFavorite,
    string Status,
    List<int> JournalItemIds,
    List<int> TagIds,
    int Streak,
    DateTimeOffset CreatedOn,
    string CreatedBy,
    DateTimeOffset? ModifiedOn,
    string? ModifiedBy);
