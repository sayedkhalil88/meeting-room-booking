using MapsterMapper;
using MeetingRoomBooking.Api.Common;
using MeetingRoomBooking.Api.Data;
using MeetingRoomBooking.Api.DTOs;
using MeetingRoomBooking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomBooking.Api.Services;

public class BookingService : IBookingService
{
    private readonly AppDbContext _dbContext;
    private readonly IMapper _mapper;
    private readonly TimeProvider _timeProvider;
    private readonly BookingTimeValidator _timeValidator;

    public BookingService(
        AppDbContext dbContext,
        IMapper mapper,
        TimeProvider timeProvider,
        BookingTimeValidator timeValidator)
    {
        _dbContext = dbContext;
        _mapper = mapper;
        _timeProvider = timeProvider;
        _timeValidator = timeValidator;
    }

    public async Task<Result<BookingDto>> CreateBookingAsync(
        CreateBookingRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            return Result<BookingDto>.Validation("Booking details are required.");
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return Result<BookingDto>.Validation("Title is required.");
        }

        if (request.Title.Trim().Length > 200)
        {
            return Result<BookingDto>.Validation("Title must not exceed 200 characters.");
        }

        if (string.IsNullOrWhiteSpace(request.BookedBy))
        {
            return Result<BookingDto>.Validation("BookedBy is required.");
        }

        if (request.BookedBy.Trim().Length > 150)
        {
            return Result<BookingDto>.Validation("BookedBy must not exceed 150 characters.");
        }

        var timeValidation = _timeValidator.ValidateTimeSlot(request.StartTime, request.EndTime);
        if (!timeValidation.IsSuccess)
        {
            return Result<BookingDto>.Validation(timeValidation.ErrorMessage!);
        }

        var roomExists = await _dbContext.Rooms
            .AsNoTracking()
            .AnyAsync(r => r.Id == request.RoomId, cancellationToken);

        if (!roomExists)
        {
            return Result<BookingDto>.NotFound($"Room with ID {request.RoomId} was not found.");
        }

        var (startTime, endTime) = timeValidation.Value;

        var hasOverlap = await _dbContext.Bookings
            .AsNoTracking()
            .AnyAsync(
                b => b.RoomId == request.RoomId && b.StartTime < endTime && b.EndTime > startTime,
                cancellationToken);

        if (hasOverlap)
        {
            return Result<BookingDto>.Conflict("This room is already booked for the requested time slot.");
        }

        var booking = _mapper.Map<Booking>(request);
        booking.StartTime = startTime;
        booking.EndTime = endTime;
        booking.CreatedAt = _timeProvider.GetUtcNow().UtcDateTime;

        _dbContext.Bookings.Add(booking);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<BookingDto>(booking);
        return Result<BookingDto>.Success(dto);
    }

    public async Task<Result> CancelBookingAsync(int bookingId, CancellationToken cancellationToken = default)
    {
        var booking = await _dbContext.Bookings.FindAsync(new object[] { bookingId }, cancellationToken);
        if (booking is null)
        {
            return Result.NotFound($"Booking with ID {bookingId} was not found.");
        }

        _dbContext.Bookings.Remove(booking);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
