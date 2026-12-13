using MeetingRoomBooking.Api.Common;
using MeetingRoomBooking.Api.DTOs;

namespace MeetingRoomBooking.Api.Services;

public interface IRoomService
{
    Task<Result<IReadOnlyList<RoomDto>>> GetAllRoomsAsync(CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<BookingDto>>> GetRoomBookingsAsync(int roomId, string? date, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<RoomDto>>> GetAvailableRoomsAsync(DateTime startTime, DateTime endTime, int minCapacity = 1, CancellationToken cancellationToken = default);
}
