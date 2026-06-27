using LeoniRFID.Models;
using LeoniRFID.Services;

namespace LeoniRFID.Helpers;

/// <summary>
/// Centralizes ScanEvent creation and persistence, replacing the repeated
/// inline construction that was duplicated across ScanViewModel,
/// MaintenanceSessionViewModel, and MachineDetailViewModel.
/// </summary>
public static class ScanEventFactory
{
    /// <summary>
    /// Creates a ScanEvent, persists it via the data service, and returns it.
    /// </summary>
    public static async Task<ScanEvent> CreateAndSaveAsync(
        IDataService dataService,
        string tagId,
        int machineId,
        string eventType,
        string? notes = null,
        string? scannerId = Constants.AllowedScannerId)
    {
        var scanEvent = new ScanEvent
        {
            TagId = tagId,
            MachineId = machineId,
            UserId = dataService.CurrentProfile?.Id,
            EventType = eventType,
            Notes = notes,
            Timestamp = DateTime.UtcNow,
            ScannerId = scannerId
        };

        await dataService.SaveScanEventAsync(scanEvent);
        return scanEvent;
    }
}
