using AutoMapper;
using JAM.Application.Commands.JournalItems.Create;
using JAM.Application.Commands.JournalItems.Update;
using JAM.Application.DTOs;
using JAM.Domain.Entities;

namespace JAM.Application.Mappings;

public class JournalItemMappingProfile : Profile
{
    public JournalItemMappingProfile()
    {
        CreateMap<CreateJournalItemCommand, JournalItem>();

        CreateMap<UpdateJournalItemCommand, JournalItem>();

        CreateMap<JournalItem, JournalItemDto>()
            .ForMember(dest => dest.TagIds, opt => opt.MapFrom(src => src.Tags.Select(t => t.Id).ToList()));
    }
}
