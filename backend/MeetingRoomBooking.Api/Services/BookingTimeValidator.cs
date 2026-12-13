using MeetingRoomBooking.Api.Common;

namespace MeetingRoomBooking.Api.Services;

public class BookingTimeValidator
{
    public static readonly TimeSpan WorkDayStart = new(8, 0, 0);
    public static readonly TimeSpan WorkDayEnd = new(20, 0, 0);
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(4);

    private readonly TimeProvider _timeProvider;

    public BookingTimeValidator(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public Result<(DateTime StartTime, DateTime EndTime)> ValidateTimeSlot(DateTime rawStartTime, DateTime rawEndTime)
    {
        if (rawStartTime == default || rawEndTime == default)
        {
            return Result<(DateTime, DateTime)>.Validation("Start time and end time are required.");
        }

        var startTime = NormalizeToLocalWallClock(rawStartTime);
        var endTime = NormalizeToLocalWallClock(rawEndTime);

        if (endTime <= startTime)
        {
            return Result<(DateTime, DateTime)>.Validation("End time must be strictly after start time.");
        }

        var now = _timeProvider.GetLocalNow().DateTime;
        if (startTime < now)
        {
            return Result<(DateTime, DateTime)>.Validation("Bookings cannot be made in the past.");
        }

        if (startTime.Date != endTime.Date)
        {
            return Result<(DateTime, DateTime)>.Validation("Bookings must start and end on the same calendar day.");
        }

        if (startTime.TimeOfDay < WorkDayStart || endTime.TimeOfDay > WorkDayEnd)
        {
            return Result<(DateTime, DateTime)>.Validation("Bookings must be within working hours (08:00 to 20:00).");
        }

        if (endTime - startTime > MaxDuration)
        {
            return Result<(DateTime, DateTime)>.Validation("Booking duration cannot exceed 4 hours.");
        }

        return Result<(DateTime, DateTime)>.Success((startTime, endTime));
    }

    private DateTime NormalizeToLocalWallClock(DateTime dateTime)
    {
        if (dateTime.Kind == DateTimeKind.Utc)
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(dateTime, _timeProvider.LocalTimeZone);
            return DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        }

        return DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified);
    }
}
