namespace MeetingRoomBooking.Tests.Helpers;

public sealed class FixedTimeProvider : TimeProvider
{
    private DateTimeOffset _utcNow;
    private readonly TimeZoneInfo _localTimeZone;

    public FixedTimeProvider(DateTimeOffset utcNow, TimeZoneInfo? localTimeZone = null)
    {
        _utcNow = utcNow;
        _localTimeZone = localTimeZone ?? TimeZoneInfo.Utc;
    }

    public override DateTimeOffset GetUtcNow() => _utcNow;

    public override TimeZoneInfo LocalTimeZone => _localTimeZone;

    public void SetUtcNow(DateTimeOffset utcNow) => _utcNow = utcNow;
}
