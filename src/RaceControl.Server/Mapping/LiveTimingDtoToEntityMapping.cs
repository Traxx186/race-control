using AutoMapper;
using RaceControl.Data.Dtos.LiveTimingDtos;
using RaceControl.Database.Entities;

namespace RaceControl.Server.Mapping;

public class LiveTimingDtoToEntityMapping : Profile
{
    public LiveTimingDtoToEntityMapping()
    {
        CreateMap<RaceControlMessageLiveTimingDto, RaceControlMessage>()
            .ForMember(dest => dest.Date, opt => opt.MapFrom(src => src.Utc.ToUniversalTime()))
            .ForMember(dest => dest.Category, opt => opt.MapFrom(src => RaceControlMessage.ParseCategory(src.Category)))
            .ForMember(dest => dest.Scope, opt => opt.MapFrom(src => RaceControlMessage.ParseScope(src.Scope)))
            .ForMember(dest => dest.DriverNumber,
                opt => opt.MapFrom(src =>
                    !string.IsNullOrWhiteSpace(src.RacingNumber)
                        ? int.Parse(src.RacingNumber)
                        : (int?)null
                )
            );

        CreateMap<SessionStatusMessageLiveTimingDto, RaceControlMessage>()
            .ForMember(dest => dest.Date, opt => opt.MapFrom(_ => DateTime.UtcNow))
            .ForMember(dest => dest.Category, opt => opt.MapFrom(_ => MessageCategory.SessionStatus))
            .ForMember(dest => dest.Message, opt => opt.MapFrom(src => $"SESSION {(src.Status ?? src.Value ?? string.Empty).ToUpperInvariant()}"));
    }
}