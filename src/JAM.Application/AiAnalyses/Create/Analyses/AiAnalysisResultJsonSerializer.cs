using JAM.Application.DTOs;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace JAM.Application.AiAnalyses.Create.Analyses;

public interface IAiAnalysisResultJsonSerializer
{
    string Serialize(AiAnalysisResultDto result);
    bool TryDeserialize(string? json, out AiAnalysisResultDto? result);
    AiAnalysisResultDto Deserialize(string? json, int aiAnalysisId);
}

public sealed class AiAnalysisResultJsonSerializer : IAiAnalysisResultJsonSerializer
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
        }
    };

    public string Serialize(AiAnalysisResultDto result)
    {
        return JsonSerializer.Serialize(result, SerializerOptions);
    }

    public bool TryDeserialize(string? json, out AiAnalysisResultDto? result)
    {
        result = null;

        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            result = ParseResult(document.RootElement);
            return result is not null;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    public AiAnalysisResultDto Deserialize(string? json, int aiAnalysisId)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new InvalidOperationException($"AiAnalysis '{aiAnalysisId}' has invalid persisted ResultJson. ResultJson is empty.");
        }

        if (!TryDeserialize(json, out var result) || result is null)
        {
            throw new InvalidOperationException($"AiAnalysis '{aiAnalysisId}' has invalid persisted ResultJson. ResultJson is not valid JSON.");
        }

        if (result.Insights is null)
        {
            throw new InvalidOperationException($"AiAnalysis '{aiAnalysisId}' has invalid persisted ResultJson. ResultJson is missing insights.");
        }

        if (result.Recommendations is null)
        {
            throw new InvalidOperationException($"AiAnalysis '{aiAnalysisId}' has invalid persisted ResultJson. ResultJson is missing recommendations.");
        }

        if (result.Insights.Any(x => x is null))
        {
            throw new InvalidOperationException($"AiAnalysis '{aiAnalysisId}' has invalid persisted ResultJson. ResultJson contains a null insight item.");
        }

        if (result.Recommendations.Any(x => x is null))
        {
            throw new InvalidOperationException($"AiAnalysis '{aiAnalysisId}' has invalid persisted ResultJson. ResultJson contains a null recommendation item.");
        }

        if (result.Recommendations.Any(x => string.IsNullOrWhiteSpace(x.Task) || string.IsNullOrWhiteSpace(x.Why)))
        {
            throw new InvalidOperationException($"AiAnalysis '{aiAnalysisId}' has invalid persisted ResultJson. ResultJson contains an incomplete recommendation item.");
        }

        if (!Enum.IsDefined(result.Mood))
        {
            throw new InvalidOperationException($"AiAnalysis '{aiAnalysisId}' has invalid persisted ResultJson. ResultJson contains an invalid mood.");
        }

        return result;
    }

    private static AiAnalysisResultDto ParseResult(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException("AI analysis payload root must be a JSON object.");
        }

        return new AiAnalysisResultDto(
            Opening: GetOptionalString(root, "opening"),
            Summary: GetOptionalString(root, "summary"),
            Insights: ParseInsights(root),
            Recommendations: ParseRecommendations(root),
            Closing: GetOptionalString(root, "closing"),
            Quote: GetNullableString(root, "quote"),
            Mood: ParseMood(root));
    }

    private static List<AiAnalysisInsightDto> ParseInsights(JsonElement root)
    {
        if (!root.TryGetProperty("insights", out var insightsElement) || insightsElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException("AI analysis payload is missing insights.");
        }

        var insights = new List<AiAnalysisInsightDto>();

        foreach (var insightElement in insightsElement.EnumerateArray())
        {
            if (insightElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException("AI analysis payload contains an invalid insight item.");
            }

            insights.Add(new AiAnalysisInsightDto(
                Title: GetOptionalString(insightElement, "title"),
                Body: GetOptionalString(insightElement, "body"),
                Emoji: GetNullableString(insightElement, "emoji"),
                EvidenceFromText: GetNullableString(insightElement, "evidenceFromText")));
        }

        return insights;
    }

    private static List<AiAnalysisRecommendationDto> ParseRecommendations(JsonElement root)
    {
        if (!root.TryGetProperty("recommendations", out var recommendationsElement) || recommendationsElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException("AI analysis payload is missing recommendations.");
        }

        var recommendations = new List<AiAnalysisRecommendationDto>();

        foreach (var recommendationElement in recommendationsElement.EnumerateArray())
        {
            if (recommendationElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException("AI analysis payload contains an invalid recommendation item.");
            }

            recommendations.Add(new AiAnalysisRecommendationDto(
                Task: GetOptionalString(recommendationElement, "task"),
                Why: GetOptionalString(recommendationElement, "why")));
        }

        return recommendations;
    }

    private static AiAnalysisMood ParseMood(JsonElement root)
    {
        var moodValue = GetOptionalString(root, "mood");

        if (!Enum.TryParse<AiAnalysisMood>(moodValue, ignoreCase: true, out var mood))
        {
            throw new InvalidOperationException("AI analysis payload contains an invalid mood.");
        }

        return mood;
    }

    private static string GetOptionalString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property))
        {
            return string.Empty;
        }

        return property.ValueKind switch
        {
            JsonValueKind.String => property.GetString() ?? string.Empty,
            JsonValueKind.Null => string.Empty,
            _ => property.ToString()
        };
    }

    private static string? GetNullableString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property))
        {
            return null;
        }

        return property.ValueKind switch
        {
            JsonValueKind.Null => null,
            JsonValueKind.String => property.GetString(),
            _ => property.ToString()
        };
    }
}
