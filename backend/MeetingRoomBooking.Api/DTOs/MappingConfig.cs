using Mapster;
using MeetingRoomBooking.Api.Models;

namespace MeetingRoomBooking.Api.DTOs;

public static class MappingConfig
{
    public static void RegisterMappings(TypeAdapterConfig config)
    {
        config.NewConfig<Room, RoomDto>();

        config.NewConfig<Booking, BookingDto>();

        config.NewConfig<CreateBookingRequest, Booking>()
            .Map(dest => dest.Title, src => src.Title.Trim())
            .Map(dest => dest.BookedBy, src => src.BookedBy.Trim())
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.Room!)
            .Ignore(dest => dest.CreatedAt);
    }
}
