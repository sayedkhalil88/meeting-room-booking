namespace MeetingRoomBooking.Api.DTOs;

public sealed record BookingDto(
    int Id,
    int RoomId,
    string Title,
    string BookedBy,
    DateTime StartTime,
    DateTime EndTime,
    DateTime CreatedAt);
