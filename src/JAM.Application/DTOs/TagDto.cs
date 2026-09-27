namespace JAM.Application.DTOs;

public record TagDto(
    int Id,
    string Name,
    string Color,
    List<int> JournalItemIds,
    DateTimeOffset CreatedOn,
    string CreatedBy,
    DateTimeOffset? ModifiedOn,
    string? ModifiedBy);
