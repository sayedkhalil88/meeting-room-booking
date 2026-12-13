using MeetingRoomBooking.Api.Common;
using MeetingRoomBooking.Api.Data;
using MeetingRoomBooking.Api.DTOs;
using MeetingRoomBooking.Api.Services;
using MeetingRoomBooking.Tests.Helpers;

namespace MeetingRoomBooking.Tests;

public class RoomServiceTests
{
    private static readonly DateTimeOffset FixedNowUtc = new(2026, 12, 15, 9, 0, 0, TimeSpan.Zero);

    private static (RoomService RoomService, BookingService BookingService, TestDbContextScope Scope) CreateSut(
        bool seedRooms = true)
    {
        var scope = TestDbContextScope.Create(seedRooms);
        var timeProvider = new FixedTimeProvider(FixedNowUtc);
        var validator = new BookingTimeValidator(timeProvider);
        var roomService = new RoomService(scope.DbContext, scope.Mapper, validator);
        var bookingService = new BookingService(scope.DbContext, scope.Mapper, timeProvider, validator);
        return (roomService, bookingService, scope);
    }

    [Fact]
    public void DbInitializer_SeedCalledTwice_IsIdempotentWithFiveVariedRooms()
    {
        using var scope = TestDbContextScope.Create(seedRooms: false);

        DbInitializer.Seed(scope.DbContext);
        DbInitializer.Seed(scope.DbContext);

        var rooms = scope.DbContext.Rooms.OrderBy(r => r.Id).ToList();
        Assert.Equal(5, rooms.Count);
        Assert.True(rooms.Select(r => r.Capacity).Distinct().Count() >= 4);
        Assert.True(rooms.Select(r => r.Floor).Distinct().Count() >= 3);
    }

    [Fact]
    public async Task GetAllRoomsAsync_ReturnsAllFiveSeededRoomsOrderedById()
    {
        var (roomService, _, scope) = CreateSut();
        using var _ = scope;

        var result = await roomService.GetAllRoomsAsync();

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(5, result.Value!.Count);
        Assert.Equal(result.Value.OrderBy(r => r.Id).Select(r => r.Id), result.Value.Select(r => r.Id));
    }

    [Fact]
    public async Task GetRoomBookingsAsync_ReturnsBookingsOrderedByStartTimeAscending()
    {
        var (roomService, bookingService, scope) = CreateSut();
        using var _ = scope;

        await bookingService.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Afternoon Review",
            BookedBy = "c@company.com",
            StartTime = new DateTime(2026, 12, 16, 14, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 15, 0, 0)
        });
        await bookingService.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Morning Standup",
            BookedBy = "a@company.com",
            StartTime = new DateTime(2026, 12, 16, 9, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 10, 0, 0)
        });
        await bookingService.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Midday Demo",
            BookedBy = "b@company.com",
            StartTime = new DateTime(2026, 12, 16, 11, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 12, 0, 0)
        });
        // Different date and different room should not appear
        await bookingService.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Next Day",
            BookedBy = "d@company.com",
            StartTime = new DateTime(2026, 12, 17, 9, 0, 0),
            EndTime = new DateTime(2026, 12, 17, 10, 0, 0)
        });
        await bookingService.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 2,
            Title = "Other Room",
            BookedBy = "e@company.com",
            StartTime = new DateTime(2026, 12, 16, 10, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 11, 0, 0)
        });

        var result = await roomService.GetRoomBookingsAsync(1, "2026-12-16");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(3, result.Value!.Count);
        Assert.Equal(["Morning Standup", "Midday Demo", "Afternoon Review"], result.Value.Select(b => b.Title));
    }

    [Fact]
    public async Task GetRoomBookingsAsync_WhenNoBookingsOnDate_ReturnsEmptyList()
    {
        var (roomService, _, scope) = CreateSut();
        using var _ = scope;

        var result = await roomService.GetRoomBookingsAsync(1, "2026-12-20");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Empty(result.Value!);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("2026/12/16")]
    [InlineData("16-12-2026")]
    [InlineData("2026-02-30")]
    [InlineData("not-a-date")]
    public async Task GetRoomBookingsAsync_InvalidOrMissingDate_ReturnsValidationError(string? invalidDate)
    {
        var (roomService, _, scope) = CreateSut();
        using var _ = scope;

        var result = await roomService.GetRoomBookingsAsync(1, invalidDate);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public async Task GetRoomBookingsAsync_NonExistentRoom_ReturnsNotFound()
    {
        var (roomService, _, scope) = CreateSut();
        using var _ = scope;

        var result = await roomService.GetRoomBookingsAsync(999, "2026-12-16");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task GetAvailableRoomsAsync_DefaultMinCapacity_ExcludesOverlappingRooms()
    {
        var (roomService, bookingService, scope) = CreateSut();
        using var _ = scope;

        await bookingService.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 1,
            Title = "Room 1 Busy",
            BookedBy = "a@company.com",
            StartTime = new DateTime(2026, 12, 16, 10, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 11, 0, 0)
        });
        await bookingService.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 3,
            Title = "Room 3 Busy",
            BookedBy = "b@company.com",
            StartTime = new DateTime(2026, 12, 16, 10, 30, 0),
            EndTime = new DateTime(2026, 12, 16, 12, 0, 0)
        });

        var result = await roomService.GetAvailableRoomsAsync(
            new DateTime(2026, 12, 16, 10, 15, 0),
            new DateTime(2026, 12, 16, 11, 15, 0));

        Assert.True(result.IsSuccess);
        Assert.Equal([2, 4, 5], result.Value!.Select(r => r.Id));
    }

    [Fact]
    public async Task GetAvailableRoomsAsync_MinCapacityFilter_ReturnsOnlyMatchingFreeRooms()
    {
        var (roomService, bookingService, scope) = CreateSut();
        using var _ = scope;

        // Room 3 has capacity 10; Room 4 has 16; Room 5 has 24
        await bookingService.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 3,
            Title = "Cedar Booked",
            BookedBy = "a@company.com",
            StartTime = new DateTime(2026, 12, 16, 10, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 11, 0, 0)
        });

        var result = await roomService.GetAvailableRoomsAsync(
            new DateTime(2026, 12, 16, 10, 0, 0),
            new DateTime(2026, 12, 16, 11, 0, 0),
            minCapacity: 10);

        Assert.True(result.IsSuccess);
        Assert.Equal([4, 5], result.Value!.Select(r => r.Id));
        Assert.All(result.Value!, r => Assert.True(r.Capacity >= 10));
    }

    [Fact]
    public async Task GetAvailableRoomsAsync_BackToBackBookings_IncludesRoomAsAvailable()
    {
        var (roomService, bookingService, scope) = CreateSut();
        using var _ = scope;

        await bookingService.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 3,
            Title = "Before Slot",
            BookedBy = "a@company.com",
            StartTime = new DateTime(2026, 12, 16, 9, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 10, 0, 0)
        });
        await bookingService.CreateBookingAsync(new CreateBookingRequest
        {
            RoomId = 3,
            Title = "After Slot",
            BookedBy = "b@company.com",
            StartTime = new DateTime(2026, 12, 16, 11, 0, 0),
            EndTime = new DateTime(2026, 12, 16, 12, 0, 0)
        });

        var result = await roomService.GetAvailableRoomsAsync(
            new DateTime(2026, 12, 16, 10, 0, 0),
            new DateTime(2026, 12, 16, 11, 0, 0),
            minCapacity: 10);

        Assert.True(result.IsSuccess);
        Assert.Equal([3, 4, 5], result.Value!.Select(r => r.Id));
    }

    [Fact]
    public async Task GetAvailableRoomsAsync_MinCapacityExceedsAllRooms_ReturnsEmptyList()
    {
        var (roomService, _, scope) = CreateSut();
        using var _ = scope;

        var result = await roomService.GetAvailableRoomsAsync(
            new DateTime(2026, 12, 16, 10, 0, 0),
            new DateTime(2026, 12, 16, 11, 0, 0),
            minCapacity: 100);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task GetAvailableRoomsAsync_NonPositiveMinCapacity_ReturnsValidationError(int invalidCapacity)
    {
        var (roomService, _, scope) = CreateSut();
        using var _ = scope;

        var result = await roomService.GetAvailableRoomsAsync(
            new DateTime(2026, 12, 16, 10, 0, 0),
            new DateTime(2026, 12, 16, 11, 0, 0),
            minCapacity: invalidCapacity);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Theory]
    [InlineData(2026, 12, 15, 8, 30, 2026, 12, 15, 9, 30)]  // Past start time
    [InlineData(2026, 12, 16, 11, 0, 2026, 12, 16, 10, 0)]  // End before start
    [InlineData(2026, 12, 16, 10, 0, 2026, 12, 16, 10, 0)]  // End equal to start
    [InlineData(2026, 12, 16, 7, 30, 2026, 12, 16, 9, 0)]   // Before 08:00
    [InlineData(2026, 12, 16, 19, 0, 2026, 12, 16, 20, 30)] // After 20:00
    [InlineData(2026, 12, 16, 19, 0, 2026, 12, 17, 9, 0)]   // Multi-day
    [InlineData(2026, 12, 16, 8, 0, 2026, 12, 16, 12, 1)]   // Exceeds 4 hours
    public async Task GetAvailableRoomsAsync_InvalidTimeSlot_ReturnsValidationError(
        int sy, int sm, int sd, int sh, int smin,
        int ey, int em, int ed, int eh, int emin)
    {
        var (roomService, _, scope) = CreateSut();
        using var _ = scope;

        var result = await roomService.GetAvailableRoomsAsync(
            new DateTime(sy, sm, sd, sh, smin, 0),
            new DateTime(ey, em, ed, eh, emin, 0));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }
}
