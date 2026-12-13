using MeetingRoomBooking.Api.Common;
using MeetingRoomBooking.Api.DTOs;

namespace MeetingRoomBooking.Api.Services;

public interface IBookingService
{
    Task<Result<BookingDto>> CreateBookingAsync(CreateBookingRequest request, CancellationToken cancellationToken = default);
    Task<Result> CancelBookingAsync(int bookingId, CancellationToken cancellationToken = default);
}
