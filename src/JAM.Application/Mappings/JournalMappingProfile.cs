using AutoMapper;
using JAM.Application.Commands.Journals.Create;
using JAM.Application.Commands.Journals.Update;
using JAM.Application.DTOs;
using JAM.Domain.Entities;

namespace JAM.Application.Mappings;

public class JournalMappingProfile : Profile
{
    public JournalMappingProfile()
    {
        CreateMap<CreateJournalCommand, Journal>();

        CreateMap<UpdateJournalCommand, Journal>();

        CreateMap<Journal, JournalDto>();
    }
}
