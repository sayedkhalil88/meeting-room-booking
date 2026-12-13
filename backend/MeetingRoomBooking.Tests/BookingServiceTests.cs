using MeetingRoomBooking.Api.Common;
using MeetingRoomBooking.Api.DTOs;
using MeetingRoomBooking.Api.Services;
using MeetingRoomBooking.Tests.Helpers;

namespace MeetingRoomBooking.Tests;

public class BookingServiceTests
{
    private static readonly DateTimeOffset FixedNowUtc = new(2026, 12, 15, 9, 0, 0, TimeSpan.Zero);

    private static (BookingService Service, FixedTimeProvider TimeProvider, TestDbContextScope Scope) CreateSut()
    {
        var scope = TestDbContextScope.Create();
        var timeProvider = new FixedTimeProvider(FixedNowUtc);
        var validator = new BookingTimeValidator(timeProvider);
        var service = new BookingService(scope.DbContext, scope.Mapper, timeProvider, validator);
        return (service, timeProvider, scope);
    }

    [Fact]
    public async Task CreateBookingAsync_ValidRequest_CreatesTrimmedBookingWithCreatedAt()
    {
        var (service, _, scope) = CreateSut();
        using var _ = scope;

        var request = new CreateBookingRequest
        {
            RoomId = 1,
            Title = "  Sprint Planning  ",
            BookedBy = "  alex@company.com  ",
            StartTime = new DateTime(2026, 12, 16, 10, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 11, 30, 0)
        };

        var result = await service.CreateBookingAsync(request);

        Assert.True(result.IsSuccess);
        Assert.Equal(ErrorType.None, result.ErrorType);
        Assert.NotNull(result.Value);
        Assert.True(result.Value!.Id > 0);
        Assert.Equal(1, result.Value.RoomId);
        Assert.Equal("Sprint Planning", result.Value.Title);
        Assert.Equal("alex@company.com", result.Value.BookedBy);
        Assert.Equal(new DateTime(2026, 12, 16, 10, 0, 0), result.Value.StartTime);
        Assert.Equal(new DateTime(2026, 12, 16, 11, 30, 0), result.Value.EndTime);
        Assert.Equal(FixedNowUtc.UtcDateTime, result.Value.CreatedAt);
    }

    [Theory]
    [InlineData(2026, 12, 16, 8, 0, 12, 0)]   // Exact 08:00 start & exact 4-hour max
    [InlineData(2026, 12, 16, 16, 0, 20, 0)]  // Exact 20:00 end & exact 4-hour max
    [InlineData(2026, 12, 15, 9, 0, 9, 30)]   // Exact current time (not in past)
    public async Task CreateBookingAsync_ValidBoundarySlots_Succeeds(
        int year, int month, int day, int startHour, int startMinute, int endHour, int endMinute)
    {
        var (service, _, scope) = CreateSut();
        using var _ = scope;

        var request = new CreateBookingRequest
        {
            RoomId = 2,
            Title = "Boundary Check",
            BookedBy = "qa@company.com",
            StartTime = new DateTime(year, month, day, startHour, startMinute, 0),
            EndTime = new DateTime(year, month, day, endHour, endMinute, 0)
        };

        var result = await service.CreateBookingAsync(request);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public async Task CreateBookingAsync_EmptyOrWhitespaceTitle_ReturnsValidationError(string invalidTitle)
    {
        var (service, _, scope) = CreateSut();
        using var _ = scope;

        var request = new CreateBookingRequest
        {
            RoomId = 1,
            Title = invalidTitle,
            BookedBy = "alex@company.com",
            StartTime = new DateTime(2026, 12, 16, 10, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 11, 0, 0)
        };

        var result = await service.CreateBookingAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateBookingAsync_EmptyOrWhitespaceBookedBy_ReturnsValidationError(string invalidBookedBy)
    {
        var (service, _, scope) = CreateSut();
        using var _ = scope;

        var request = new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Weekly Sync",
            BookedBy = invalidBookedBy,
            StartTime = new DateTime(2026, 12, 16, 10, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 11, 0, 0)
        };

        var result = await service.CreateBookingAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
    }

    [Fact]
    public async Task CreateBookingAsync_NonExistentRoom_ReturnsNotFound()
    {
        var (service, _, scope) = CreateSut();
        using var _ = scope;

        var request = new CreateBookingRequest
        {
            RoomId = 999,
            Title = "Ghost Room Meeting",
            BookedBy = "alex@company.com",
            StartTime = new DateTime(2026, 12, 16, 10, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 11, 0, 0)
        };

        var result = await service.CreateBookingAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Theory]
    [InlineData(10, 0, 10, 0)] // Equal start and end
    [InlineData(11, 0, 10, 0)] // End before start
    public async Task CreateBookingAsync_EndNotAfterStart_ReturnsValidationError(
        int startHour, int startMinute, int endHour, int endMinute)
    {
        var (service, _, scope) = CreateSut();
        using var _ = scope;

        var request = new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Invalid Order",
            BookedBy = "alex@company.com",
            StartTime = new DateTime(2026, 12, 16, startHour, startMinute, 0),
            EndTime = new DateTime(2026, 12, 16, endHour, endMinute, 0)
        };

        var result = await service.CreateBookingAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Theory]
    [InlineData(2026, 12, 14, 10, 0, 0, 11, 0, 0)]  // Yesterday
    [InlineData(2026, 12, 15, 8, 30, 0, 9, 30, 0)]  // Earlier today
    [InlineData(2026, 12, 15, 8, 59, 59, 9, 30, 0)] // 1 second before FixedNowUtc
    public async Task CreateBookingAsync_StartTimeInPast_ReturnsValidationError(
        int year, int month, int day, int sh, int sm, int ss, int eh, int em, int es)
    {
        var (service, _, scope) = CreateSut();
        using var _ = scope;

        var request = new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Past Meeting",
            BookedBy = "alex@company.com",
            StartTime = new DateTime(year, month, day, sh, sm, ss),
            EndTime = new DateTime(year, month, day, eh, em, es)
        };

        var result = await service.CreateBookingAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains("past", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(7, 59, 9, 0)]  // Starts 1 minute before 08:00
    [InlineData(7, 0, 8, 0)]   // Completely before 08:00
    [InlineData(19, 0, 20, 1)] // Ends 1 minute after 20:00
    [InlineData(20, 0, 21, 0)] // Completely after 20:00
    public async Task CreateBookingAsync_OutsideWorkingHours_ReturnsValidationError(
        int startHour, int startMinute, int endHour, int endMinute)
    {
        var (service, _, scope) = CreateSut();
        using var _ = scope;

        var request = new CreateBookingRequest
        {
            RoomId = 1,
            Title = "After Hours",
            BookedBy = "alex@company.com",
            StartTime = new DateTime(2026, 12, 16, startHour, startMinute, 0),
            EndTime = new DateTime(2026, 12, 16, endHour, endMinute, 0)
        };

        var result = await service.CreateBookingAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains("08:00", result.ErrorMessage);
    }

    [Theory]
    [InlineData(2026, 12, 16, 19, 0, 2026, 12, 17, 9, 0)]  // Overnight across work hours
    [InlineData(2026, 12, 16, 23, 0, 2026, 12, 17, 1, 0)]  // Short 2h span crossing midnight
    [InlineData(2026, 12, 16, 19, 0, 2026, 12, 17, 0, 0)]  // Ends at midnight next day
    public async Task CreateBookingAsync_MultiDayBooking_ReturnsValidationError(
        int sy, int sm, int sd, int sh, int smin,
        int ey, int em, int ed, int eh, int emin)
    {
        var (service, _, scope) = CreateSut();
        using var _ = scope;

        var request = new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Multi-Day Workshop",
            BookedBy = "alex@company.com",
            StartTime = new DateTime(sy, sm, sd, sh, smin, 0),
            EndTime = new DateTime(ey, em, ed, eh, emin, 0)
        };

        var result = await service.CreateBookingAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains("same calendar day", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(8, 0, 12, 1)]  // 4 hours and 1 minute
    [InlineData(9, 0, 14, 0)]  // 5 hours
    public async Task CreateBookingAsync_ExceedsMaxFourHours_ReturnsValidationError(
        int startHour, int startMinute, int endHour, int endMinute)
    {
        var (service, _, scope) = CreateSut();
        using var _ = scope;

        var request = new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Too Long Workshop",
            BookedBy = "alex@company.com",
            StartTime = new DateTime(2026, 12, 16, startHour, startMinute, 0),
            EndTime = new DateTime(2026, 12, 16, endHour, endMinute, 0)
        };

        var result = await service.CreateBookingAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains("4 hours", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(10, 0, 11, 0)]  // Exact match
    [InlineData(9, 30, 10, 30)] // Partial overlap at start
    [InlineData(10, 30, 11, 30)]// Partial overlap at end
    [InlineData(10, 15, 10, 45)]// Enclosed within existing
    [InlineData(9, 0, 12, 0)]   // Enclosing existing
    public async Task CreateBookingAsync_OverlappingSameRoom_ReturnsConflict(
        int startHour, int startMinute, int endHour, int endMinute)
    {
        var (service, _, scope) = CreateSut();
        using var _ = scope;

        var existing = await service.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Existing Meeting",
            BookedBy = "owner@company.com",
            StartTime = new DateTime(2026, 12, 16, 10, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 11, 0, 0)
        });
        Assert.True(existing.IsSuccess);

        var conflicting = await service.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Conflicting Meeting",
            BookedBy = "other@company.com",
            StartTime = new DateTime(2026, 12, 16, startHour, startMinute, 0),
            EndTime = new DateTime(2026, 12, 16, endHour, endMinute, 0)
        });

        Assert.False(conflicting.IsSuccess);
        Assert.Equal(ErrorType.Conflict, conflicting.ErrorType);
    }

    [Fact]
    public async Task CreateBookingAsync_BackToBackInSameRoom_Succeeds()
    {
        var (service, _, scope) = CreateSut();
        using var _ = scope;

        var middle = await service.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Middle Slot",
            BookedBy = "a@company.com",
            StartTime = new DateTime(2026, 12, 16, 10, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 11, 0, 0)
        });

        var before = await service.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Back-to-Back Before",
            BookedBy = "b@company.com",
            StartTime = new DateTime(2026, 12, 16, 9, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 10, 0, 0)
        });

        var after = await service.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Back-to-Back After",
            BookedBy = "c@company.com",
            StartTime = new DateTime(2026, 12, 16, 11, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 12, 0, 0)
        });

        Assert.True(middle.IsSuccess);
        Assert.True(before.IsSuccess);
        Assert.True(after.IsSuccess);
    }

    [Fact]
    public async Task CreateBookingAsync_SameTimeSlotInDifferentRoom_Succeeds()
    {
        var (service, _, scope) = CreateSut();
        using var _ = scope;

        var first = await service.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Room 1 Sync",
            BookedBy = "a@company.com",
            StartTime = new DateTime(2026, 12, 16, 10, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 11, 0, 0)
        });

        var second = await service.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 2,
            Title = "Room 2 Sync",
            BookedBy = "b@company.com",
            StartTime = new DateTime(2026, 12, 16, 10, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 11, 0, 0)
        });

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
    }

    [Fact]
    public async Task CancelBookingAsync_ExistingBooking_DeletesAndFreesSlot()
    {
        var (service, _, scope) = CreateSut();
        using var _ = scope;

        var slotStart = new DateTime(2026, 12, 16, 13, 0, 0);
        var slotEnd = new DateTime(2026, 12, 16, 14, 0, 0);

        var created = await service.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Initial Booking",
            BookedBy = "a@company.com",
            StartTime = slotStart,
            EndTime = slotEnd
        });
        Assert.True(created.IsSuccess);

        var cancelResult = await service.CancelBookingAsync(created.Value!.Id);
        Assert.True(cancelResult.IsSuccess);

        var rebooked = await service.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Rebooked Slot",
            BookedBy = "b@company.com",
            StartTime = slotStart,
            EndTime = slotEnd
        });
        Assert.True(rebooked.IsSuccess);
    }

    [Fact]
    public async Task CancelBookingAsync_NonExistentBooking_ReturnsNotFound()
    {
        var (service, _, scope) = CreateSut();
        using var _ = scope;

        var result = await service.CancelBookingAsync(9999);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }
}
