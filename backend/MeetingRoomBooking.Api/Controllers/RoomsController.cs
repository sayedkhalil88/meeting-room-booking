using MeetingRoomBooking.Api.Common;
using MeetingRoomBooking.Api.DTOs;
using MeetingRoomBooking.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomBooking.Api.Controllers;

[ApiController]
[Route("api/rooms")]
public class RoomsController : ControllerBase
{
    private readonly IRoomService _roomService;

    public RoomsController(IRoomService roomService)
    {
        _roomService = roomService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<RoomDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _roomService.GetAllRoomsAsync(cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("{id:int}/bookings")]
    [ProducesResponseType(typeof(IReadOnlyList<BookingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRoomBookings(
        int id,
        [FromQuery] string? date,
        CancellationToken cancellationToken)
    {
        var result = await _roomService.GetRoomBookingsAsync(id, date, cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("available")]
    [ProducesResponseType(typeof(IReadOnlyList<RoomDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAvailable(
        [FromQuery] DateTime? startTime,
        [FromQuery] DateTime? endTime,
        [FromQuery] int minCapacity = 1,
        CancellationToken cancellationToken = default)
    {
        if (!startTime.HasValue || !endTime.HasValue)
        {
            return Result.Validation("Query parameters 'startTime' and 'endTime' are required.")
                .ToErrorActionResult();
        }

        var result = await _roomService.GetAvailableRoomsAsync(
            startTime.Value,
            endTime.Value,
            minCapacity,
            cancellationToken);

        return result.ToActionResult();
    }
}
