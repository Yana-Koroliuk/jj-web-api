using AutoMapper;
using JAM.Application.Commands.AiPersonas.Create;
using JAM.Application.Commands.AiPersonas.Update;
using JAM.Application.DTOs;
using JAM.Domain.Entities;

namespace JAM.Application.Mappings;

public class AiPersonaMappingProfile : Profile
{
    public AiPersonaMappingProfile()
    {
        CreateMap<CreateAiPersonaCommand, AiPersona>();

        CreateMap<UpdateAiPersonaCommand, AiPersona>();

        CreateMap<AiPersona, AiPersonaDto>();
    }
}
