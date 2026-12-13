using System.Globalization;
using MapsterMapper;
using MeetingRoomBooking.Api.Common;
using MeetingRoomBooking.Api.Data;
using MeetingRoomBooking.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomBooking.Api.Services;

public class RoomService : IRoomService
{
    private readonly AppDbContext _dbContext;
    private readonly IMapper _mapper;
    private readonly BookingTimeValidator _timeValidator;

    public RoomService(AppDbContext dbContext, IMapper mapper, BookingTimeValidator timeValidator)
    {
        _dbContext = dbContext;
        _mapper = mapper;
        _timeValidator = timeValidator;
    }

    public async Task<Result<IReadOnlyList<RoomDto>>> GetAllRoomsAsync(CancellationToken cancellationToken = default)
    {
        var rooms = await _dbContext.Rooms
            .AsNoTracking()
            .OrderBy(r => r.Id)
            .ToListAsync(cancellationToken);

        var dtos = _mapper.Map<List<RoomDto>>(rooms);
        return Result<IReadOnlyList<RoomDto>>.Success(dtos);
    }

    public async Task<Result<IReadOnlyList<BookingDto>>> GetRoomBookingsAsync(
        int roomId,
        string? date,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(date) ||
            !DateOnly.TryParseExact(date.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return Result<IReadOnlyList<BookingDto>>.Validation("Query parameter 'date' is required and must use YYYY-MM-DD format.");
        }

        var roomExists = await _dbContext.Rooms
            .AsNoTracking()
            .AnyAsync(r => r.Id == roomId, cancellationToken);

        if (!roomExists)
        {
            return Result<IReadOnlyList<BookingDto>>.NotFound($"Room with ID {roomId} was not found.");
        }

        var dayStart = parsedDate.ToDateTime(TimeOnly.MinValue);
        var nextDayStart = parsedDate.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var bookings = await _dbContext.Bookings
            .AsNoTracking()
            .Where(b => b.RoomId == roomId && b.StartTime >= dayStart && b.StartTime < nextDayStart)
            .OrderBy(b => b.StartTime)
            .ToListAsync(cancellationToken);

        var dtos = _mapper.Map<List<BookingDto>>(bookings);
        return Result<IReadOnlyList<BookingDto>>.Success(dtos);
    }

    public async Task<Result<IReadOnlyList<RoomDto>>> GetAvailableRoomsAsync(
        DateTime startTime,
        DateTime endTime,
        int minCapacity = 1,
        CancellationToken cancellationToken = default)
    {
        if (minCapacity < 1)
        {
            return Result<IReadOnlyList<RoomDto>>.Validation("Minimum capacity must be at least 1.");
        }

        var timeValidation = _timeValidator.ValidateTimeSlot(startTime, endTime);
        if (!timeValidation.IsSuccess)
        {
            return Result<IReadOnlyList<RoomDto>>.Validation(timeValidation.ErrorMessage!);
        }

        var (normalizedStart, normalizedEnd) = timeValidation.Value;

        var availableRooms = await _dbContext.Rooms
            .AsNoTracking()
            .Where(r => r.Capacity >= minCapacity &&
                        !r.Bookings.Any(b => b.StartTime < normalizedEnd && b.EndTime > normalizedStart))
            .OrderBy(r => r.Capacity)
            .ThenBy(r => r.Name)
            .ToListAsync(cancellationToken);

        var dtos = _mapper.Map<List<RoomDto>>(availableRooms);
        return Result<IReadOnlyList<RoomDto>>.Success(dtos);
    }
}
