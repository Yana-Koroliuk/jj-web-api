namespace JAM.Application.DTOs;

public record PlanDto(
    string PriceId,
    string Name,
    string Description,
    long Amount,
    string Currency,
    string Interval);
