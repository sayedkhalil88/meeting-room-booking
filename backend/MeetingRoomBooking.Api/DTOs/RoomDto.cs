namespace MeetingRoomBooking.Api.DTOs;

public sealed record RoomDto(
    int Id,
    string Name,
    int Capacity,
    int Floor);
