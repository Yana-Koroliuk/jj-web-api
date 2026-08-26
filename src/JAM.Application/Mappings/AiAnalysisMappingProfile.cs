using AutoMapper;
using JAM.Application.Commands.AiAnalyses.Create;
using JAM.Application.DTOs;
using JAM.Domain.Entities;

namespace JAM.Application.Mappings;

public class AiAnalysisMappingProfile : Profile
{
    public AiAnalysisMappingProfile()
    {
        CreateMap<CreateAiAnalysisCommand, AiAnalysis>();

        CreateMap<AiAnalysis, AiAnalysisDto>();
    }
}
