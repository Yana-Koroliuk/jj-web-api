namespace JAM.Application.DTOs;

public record JournalItemDto(
    int Id,
    int JournalId,
    string ContentPlain,
    string ContentJson,
    int? Mood,
    List<TagDto> Tags,
    DateTimeOffset CreatedOn,
    string CreatedBy,
    DateTimeOffset? ModifiedOn,
    string? ModifiedBy);
