using SQLite;

namespace LeoniRFID.Models.Local;

[Table("maintenance_sessions")]
public class LocalMaintenanceSession
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public int MachineId { get; set; }
    public string? TechnicianId { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }
    public double? DurationMinutes { get; set; }
    public string? Notes { get; set; }

    public MaintenanceSession ToModel() => new()
    {
        Id = Id, MachineId = MachineId, TechnicianId = TechnicianId,
        StartedAt = StartedAt, EndedAt = EndedAt,
        DurationMinutes = DurationMinutes, Notes = Notes
    };

    public static LocalMaintenanceSession FromModel(MaintenanceSession s) => new()
    {
        Id = s.Id, MachineId = s.MachineId, TechnicianId = s.TechnicianId,
        StartedAt = s.StartedAt, EndedAt = s.EndedAt,
        DurationMinutes = s.DurationMinutes, Notes = s.Notes
    };
}
