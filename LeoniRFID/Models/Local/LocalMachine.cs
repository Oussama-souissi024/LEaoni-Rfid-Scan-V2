using SQLite;

namespace LeoniRFID.Models.Local;

[Table("machines")]
public class LocalMachine
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public string TagReference { get; set; } = string.Empty;

    public string StandardEquipmentName { get; set; } = string.Empty;
    public string Plant { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string ImmobilisationNumber { get; set; } = string.Empty;
    public string? CaoNumber { get; set; }
    public int YearOfConstruction { get; set; }
    public string EquipmentStatus { get; set; } = "Active";
    public string? Notes { get; set; }
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;

    public Machine ToModel() => new()
    {
        Id = Id,
        TagReference = TagReference,
        StandardEquipmentName = StandardEquipmentName,
        Plant = Plant,
        Area = Area,
        SerialNumber = SerialNumber,
        ImmobilisationNumber = ImmobilisationNumber,
        CaoNumber = CaoNumber,
        YearOfConstruction = YearOfConstruction,
        EquipmentStatus = EquipmentStatus,
        Notes = Notes,
        LastUpdated = LastUpdated
    };

    public static LocalMachine FromModel(Machine m) => new()
    {
        Id = m.Id,
        TagReference = m.TagReference,
        StandardEquipmentName = m.StandardEquipmentName,
        Plant = m.Plant,
        Area = m.Area,
        SerialNumber = m.SerialNumber,
        ImmobilisationNumber = m.ImmobilisationNumber,
        CaoNumber = m.CaoNumber,
        YearOfConstruction = m.YearOfConstruction,
        EquipmentStatus = m.EquipmentStatus,
        Notes = m.Notes,
        LastUpdated = m.LastUpdated
    };
}
