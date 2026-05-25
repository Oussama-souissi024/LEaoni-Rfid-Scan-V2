using SQLite;

namespace LeoniRFID.Models.Local;

[Table("departments")]
public class LocalDepartment
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public Department ToModel() => new()
    {
        Id = Id, Code = Code, Name = Name, Description = Description
    };

    public static LocalDepartment FromModel(Department d) => new()
    {
        Id = d.Id, Code = d.Code, Name = d.Name, Description = d.Description
    };
}
