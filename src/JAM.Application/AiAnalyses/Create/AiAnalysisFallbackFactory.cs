using JAM.Application.DTOs;

namespace JAM.Application.AiAnalyses.Create;

public interface IAiAnalysisFallbackFactory
{
    AiAnalysisResultDto Create();
}

public sealed class AiAnalysisFallbackFactory : IAiAnalysisFallbackFactory
{
    public AiAnalysisResultDto Create()
    {
        return new AiAnalysisResultDto(
            Opening: string.Empty,
            Summary: string.Empty,
            Insights: [],
            Recommendations: [],
            Closing: string.Empty,
            Quote: null,
            Mood: AiAnalysisMood.Neutral,
            Meta: new AiAnalysisMetaDto(AiAnalysisGenerationStatus.Limited));
    }
}
