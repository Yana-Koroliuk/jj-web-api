using JAM.Domain.UserPatterns;

namespace JAM.Application.DTOs;

public record UserPatternDto(
    int Id,
    string Title,
    string Summary,
    string? Category,
    UserPatternStatus Status,
    int ConfidenceScore,
    int EvidenceCount,
    DateTimeOffset LastSeenOn);
