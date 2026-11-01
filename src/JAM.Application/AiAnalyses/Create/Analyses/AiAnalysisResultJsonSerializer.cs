using JAM.Application.DTOs;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace JAM.Application.AiAnalyses.Create.Analyses;

public interface IAiAnalysisResultJsonSerializer
{
    string Serialize(AiAnalysisResultDto result);
    bool TryDeserialize(string? json, out AiAnalysisResultDto? result);
    AiAnalysisResultDto DeserializeOrFallback(string? json);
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
            result = JsonSerializer.Deserialize<AiAnalysisResultDto>(json, SerializerOptions);
            return result is not null;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public AiAnalysisResultDto DeserializeOrFallback(string? json)
    {
        if (TryDeserialize(json, out var result) && result is not null)
        {
            return NormalizeResult(result);
        }

        return CreateUnavailableResult();
    }

    private static AiAnalysisResultDto CreateUnavailableResult()
    {
        return new AiAnalysisResultDto(
            Opening: string.Empty,
            Summary: string.Empty,
            Insights: [],
            Recommendations: [],
            Closing: string.Empty,
            Quote: null,
            Mood: AiAnalysisMood.Neutral,
            Meta: new AiAnalysisMetaDto(AiAnalysisGenerationStatus.Unavailable));
    }

    private static AiAnalysisResultDto NormalizeResult(AiAnalysisResultDto result)
    {
        if (result.Meta is null || !Enum.IsDefined(result.Meta.GenerationStatus))
        {
            return CreateUnavailableResult();
        }

        return result with
        {
            Recommendations = result.Recommendations ?? []
        };
    }
}
