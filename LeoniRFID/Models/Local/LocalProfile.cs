using SQLite;

namespace LeoniRFID.Models.Local;

[Table("profiles")]
public class LocalProfile
{
    [PrimaryKey]
    public string Id { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = "Technician";
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; } = false;
    public string Password { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Profile ToModel() => new()
    {
        Id = Id, FullName = FullName, Role = Role,
        IsActive = IsActive, MustChangePassword = MustChangePassword,
        CreatedAt = CreatedAt
    };
}
