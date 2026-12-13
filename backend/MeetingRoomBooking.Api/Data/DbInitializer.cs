using MeetingRoomBooking.Api.Models;

namespace MeetingRoomBooking.Api.Data;

public static class DbInitializer
{
    public static void Seed(AppDbContext context)
    {
        if (context.Rooms.Any())
        {
            return;
        }

        var initialRooms = new List<Room>
        {
            new() { Name = "Atlas Huddle", Capacity = 4, Floor = 1 },
            new() { Name = "Beacon Studio", Capacity = 6, Floor = 1 },
            new() { Name = "Cedar Conference", Capacity = 10, Floor = 2 },
            new() { Name = "Horizon Boardroom", Capacity = 16, Floor = 3 },
            new() { Name = "Summit Auditorium", Capacity = 24, Floor = 4 }
        };

        context.Rooms.AddRange(initialRooms);
        context.SaveChanges();
    }
}
