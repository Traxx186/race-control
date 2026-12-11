using AutoMapper;
using RaceControl.Data.Dtos;
using RaceControl.Database.Entities;

namespace RaceControl.Server.Mapping;

public class EntityToDtoMapping : Profile
{
    public EntityToDtoMapping()
    {
        CreateMap<Championship, ChampionshipDto>()
            .ForAllMembers(opt => opt.ExplicitExpansion());

        CreateMap<Event, EventDto>()
            .ForAllMembers(opt => opt.ExplicitExpansion());

        CreateMap<Session, SessionDto>()
            .ForMember(dest => dest.Type, opt => opt.MapFrom(src => src.Type.ToString()))
            .ForAllMembers(opt => opt.ExplicitExpansion());

        CreateMap<RaceControlMessage, RaceControlMessageDto>()
            .ForAllMembers(opt => opt.ExplicitExpansion());
    }
}