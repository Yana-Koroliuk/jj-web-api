namespace JAM.Application.DTOs;

public record JournalItemDto(
    int Id,
    int JournalId,
    string ContentPlain,
    string ContentJson,
    int? Mood,
    List<TagDto> Tags,
    DateTime CreatedOn,
    string CreatedBy,
    DateTime? ModifiedOn,
    string? ModifiedBy);
