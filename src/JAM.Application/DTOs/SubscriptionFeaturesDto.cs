namespace JAM.Application.DTOs;

public record SubscriptionFeaturesDto(string? CustomerId, ICollection<string> ActiveFeatures);
