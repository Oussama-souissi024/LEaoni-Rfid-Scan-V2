using SQLite;

namespace LeoniRFID.Models.Local;

[Table("scan_events")]
public class LocalScanEvent
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public string TagId { get; set; } = string.Empty;

    public int MachineId { get; set; }
    public string? UserId { get; set; }
    public string EventType { get; set; } = "Scan";
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }
    public string? ScannerId { get; set; }

    public ScanEvent ToModel() => new()
    {
        Id = Id, TagId = TagId, MachineId = MachineId,
        UserId = UserId, EventType = EventType,
        Timestamp = Timestamp, Notes = Notes, ScannerId = ScannerId
    };

    public static LocalScanEvent FromModel(ScanEvent e) => new()
    {
        Id = e.Id, TagId = e.TagId, MachineId = e.MachineId,
        UserId = e.UserId, EventType = e.EventType,
        Timestamp = e.Timestamp, Notes = e.Notes, ScannerId = e.ScannerId
    };
}
