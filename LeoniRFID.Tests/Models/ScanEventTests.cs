using LeoniRFID.Models;

namespace LeoniRFID.Tests.Models;

public class ScanEventTests
{
    [Theory]
    [InlineData("Install", "\ud83d\udce5")]
    [InlineData("Remove", "\ud83d\udce4")]
    [InlineData("Maintenance", "\ud83d\udd27")]
    [InlineData("Registered", "\ud83c\udd95")]
    [InlineData("Scan", "\ud83d\udce1")]
    [InlineData("Other", "\ud83d\udce1")]
    public void EventIcon_ShouldReturnCorrectEmoji(string eventType, string expected)
    {
        var scanEvent = new ScanEvent { EventType = eventType };
        Assert.Equal(expected, scanEvent.EventIcon);
    }

    [Fact]
    public void TimestampDisplay_ShouldFormatCorrectly()
    {
        var scanEvent = new ScanEvent
        {
            Timestamp = new DateTime(2024, 3, 15, 14, 30, 45, DateTimeKind.Utc)
        };
        var result = scanEvent.TimestampDisplay;
        Assert.Contains("/", result);
        Assert.Contains(":", result);
    }

    [Fact]
    public void DefaultValues_ShouldBeCorrect()
    {
        var scanEvent = new ScanEvent();
        Assert.Equal(string.Empty, scanEvent.TagId);
        Assert.Equal(0, scanEvent.MachineId);
        Assert.Null(scanEvent.UserId);
        Assert.Equal("Scan", scanEvent.EventType);
        Assert.Null(scanEvent.Notes);
        Assert.Null(scanEvent.ScannerId);
    }
}
