namespace JAM.Application.DTOs;

public record UserProfileDto(
    string? FirstName,
    string? LastName,
    string? Username,
    string? Email);
