namespace MeetingRoomBooking.Api.DTOs;

public class CreateBookingRequest
{
    public int RoomId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string BookedBy { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
}
