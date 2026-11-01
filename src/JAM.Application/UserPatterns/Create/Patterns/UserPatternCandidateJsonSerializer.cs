using System.Text.Json;
using System.Text.Json.Serialization;

namespace JAM.Application.UserPatterns.Create.Patterns;

internal interface IUserPatternCandidateJsonSerializer
{
    bool TryDeserialize(string? json, out List<UserPatternCandidate>? candidates);
}

internal sealed class UserPatternCandidateJsonSerializer : IUserPatternCandidateJsonSerializer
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

    public bool TryDeserialize(string? json, out List<UserPatternCandidate>? candidates)
    {
        candidates = null;

        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            candidates = JsonSerializer.Deserialize<List<UserPatternCandidate>>(json, SerializerOptions);
            return candidates is not null;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
