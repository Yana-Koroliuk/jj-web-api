using AutoMapper;
using JAM.Application.Commands.Tags.Create;
using JAM.Application.Commands.Tags.Update;
using JAM.Application.DTOs;
using JAM.Domain.Entities;

namespace JAM.Application.Mappings;

public class TagMappingProfile : Profile
{
    public TagMappingProfile()
    {
        CreateMap<CreateTagCommand, Tag>();

        CreateMap<UpdateTagCommand, Tag>();

        CreateMap<Tag, TagDto>();
    }
}
