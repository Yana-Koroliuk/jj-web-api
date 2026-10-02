namespace JAM.Application.DTOs;

public record PlanDto(
    string PriceId,
    string LookupKey,
    string Nickname,
    string ProductName,
    string? ProductDescription,
    long AmountMinor,
    string Currency,
    string Interval,
    long IntervalCount);
