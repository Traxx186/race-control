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
            .ForAllMembers(opt => opt.ExplicitExpansion());

        CreateMap<RaceControlMessage, RaceControlMessageDto>()
            .ForAllMembers(opt => opt.ExplicitExpansion());
    }
}