namespace JAM.Application.DTOs;

public record SubscriptionFeaturesDto(string? CutomerId, ICollection<string> ActiveFeatures);
