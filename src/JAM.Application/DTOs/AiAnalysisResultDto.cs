using System.Text.Json.Serialization;

namespace JAM.Application.DTOs;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AiAnalysisMood
{
    Reflective,
    Energizing,
    Challenging,
    Neutral
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AiAnalysisGenerationStatus
{
    Ready,
    Limited,
    Unavailable
}

public record AiAnalysisMetaDto(AiAnalysisGenerationStatus GenerationStatus);

public record AiAnalysisInsightDto(
    string Title,
    string Body,
    string? Emoji,
    string? EvidenceFromText);

public record AiAnalysisRecommendationDto(
    string Title,
    string Body);

public record AiAnalysisResultDto(
    string Opening,
    string Summary,
    List<AiAnalysisInsightDto> Insights,
    List<AiAnalysisRecommendationDto> Recommendations,
    string Closing,
    string? Quote,
    AiAnalysisMood Mood,
    AiAnalysisMetaDto? Meta = null);
