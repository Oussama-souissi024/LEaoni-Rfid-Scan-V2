using LeoniRFID.Models;

namespace LeoniRFID.Tests.Models;

public class MaintenanceSessionTests
{
    [Fact]
    public void DurationDisplay_ShouldShowFormattedDuration()
    {
        var session = new MaintenanceSession { DurationMinutes = 90.5 };
        var result = session.DurationDisplay;
        Assert.Equal("01h30min", result);
    }

    [Fact]
    public void DurationDisplay_ShouldShowInProgressWhenNull()
    {
        var session = new MaintenanceSession { DurationMinutes = null };
        Assert.Equal("\u23f1\ufe0f En cours\u2026", session.DurationDisplay);
    }

    [Fact]
    public void IsActive_ShouldReturnTrueWhenEndedAtIsNull()
    {
        var session = new MaintenanceSession { EndedAt = null };
        Assert.True(session.IsActive);
    }

    [Fact]
    public void IsActive_ShouldReturnFalseWhenEndedAtIsSet()
    {
        var session = new MaintenanceSession { EndedAt = DateTime.UtcNow };
        Assert.False(session.IsActive);
    }

    [Fact]
    public void StartedAtDisplay_ShouldFormatCorrectly()
    {
        var session = new MaintenanceSession
        {
            StartedAt = new DateTime(2024, 6, 15, 10, 30, 0, DateTimeKind.Utc)
        };
        var result = session.StartedAtDisplay;
        Assert.Contains("/", result);
        Assert.Contains(":", result);
    }

    [Fact]
    public void EndedAtDisplay_ShouldReturnDashWhenNull()
    {
        var session = new MaintenanceSession { EndedAt = null };
        Assert.Equal("\u2014", session.EndedAtDisplay);
    }

    [Fact]
    public void EndedAtDisplay_ShouldFormatWhenSet()
    {
        var session = new MaintenanceSession
        {
            EndedAt = new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc)
        };
        var result = session.EndedAtDisplay;
        Assert.Contains("/", result);
        Assert.Contains(":", result);
    }

    [Fact]
    public void DefaultValues_ShouldBeCorrect()
    {
        var session = new MaintenanceSession();
        Assert.Equal(0, session.MachineId);
        Assert.Null(session.TechnicianId);
        Assert.Null(session.EndedAt);
        Assert.Null(session.DurationMinutes);
        Assert.Null(session.Notes);
    }
}
