using LeoniRFID.Models;

namespace LeoniRFID.Helpers;

/// <summary>
/// Manages a persistent maintenance timer that calculates elapsed time
/// from a MaintenanceSession's StartedAt (DB timestamp). Extracted from
/// the duplicated timer logic in ScanViewModel and MaintenanceSessionViewModel.
/// </summary>
public sealed class MaintenanceTimerService : IDisposable
{
    private System.Timers.Timer? _timer;
    private MaintenanceSession? _session;

    /// <summary>Fires on every tick with the formatted elapsed string (hh:mm:ss).</summary>
    public event Action<string>? TimerTick;

    /// <summary>Fires when the timer starts or stops.</summary>
    public event Action<bool>? ActiveChanged;

    public MaintenanceSession? CurrentSession => _session;
    public bool IsActive => _timer is not null;

    /// <summary>
    /// Starts (or restarts) the timer for the given session.
    /// </summary>
    public void Start(MaintenanceSession session)
    {
        Stop();
        _session = session;
        _timer = new System.Timers.Timer(1000);
        _timer.Elapsed += (_, _) => UpdateDisplay();
        _timer.Start();
        ActiveChanged?.Invoke(true);
        UpdateDisplay();
    }

    /// <summary>
    /// Stops the timer and resets the display.
    /// </summary>
    public void Stop()
    {
        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;
        _session = null;
        ActiveChanged?.Invoke(false);
    }

    /// <summary>
    /// Stops the timer without clearing the session reference.
    /// Intended for OnDisappearing where the session continues in DB.
    /// </summary>
    public void Pause()
    {
        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;
    }

    private void UpdateDisplay()
    {
        if (_session is null) return;
        var startUtc = _session.StartedAt.ToUniversalTime();
        var elapsed = DateTime.UtcNow - startUtc;
        MainThread.BeginInvokeOnMainThread(() =>
        {
            TimerTick?.Invoke(elapsed.ToString(@"hh\:mm\:ss"));
        });
    }

    public void Dispose()
    {
        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;
    }
}
