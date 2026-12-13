namespace MeetingRoomBooking.Api.Models;

public class Room
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int Floor { get; set; }

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
