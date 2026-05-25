using LeoniRFID.Models;

namespace LeoniRFID.Services;

/// <summary>
/// 🎓 Pédagogie PFE : Interface commune pour l'accès aux données.
/// Permet de basculer entre SupabaseService (online) et SqliteDataService (offline)
/// sans modifier les ViewModels.
/// </summary>
public interface IDataService
{
    // ── Auth / Session ──
    Profile? CurrentProfile { get; }
    bool IsAuthenticated { get; }
    bool IsAdmin { get; }
    bool IsMaintenance { get; }
    bool IsTechnician { get; }

    Task InitializeAsync();
    Task<(bool Success, string Message)> LoginAsync(string email, string password);
    Task LogoutAsync();
    Task<bool> TryRestoreSessionAsync();

    // ── Machines ──
    Task<List<Machine>> GetAllMachinesAsync();
    Task<List<Machine>> GetMachinesByPlantAsync(string plant);
    Task<List<Machine>> GetMachinesByDepartmentAsync(string dept);
    Task<Machine?> GetMachineByTagReferenceAsync(string tagRef);
    Task<Machine?> GetMachineByTagIdAsync(string tagId);
    Task<Machine?> GetMachineByIdAsync(int id);
    Task SaveMachineAsync(Machine machine);
    Task DeleteMachineAsync(Machine machine);
    Task BulkInsertMachinesAsync(List<Machine> machines);

    // ── Scan Events ──
    Task SaveScanEventAsync(ScanEvent scanEvent);
    Task<List<ScanEvent>> GetRecentEventsAsync(int count = 20);
    Task<List<ScanEvent>> GetEventsByMachineAsync(int machineId);

    // ── Departments ──
    Task<List<Department>> GetDepartmentsAsync();
    Task SaveDepartmentAsync(Department department);
    Task DeleteDepartmentAsync(Department department);

    // ── User Management ──
    Task<List<Profile>> GetAllProfilesAsync();
    Task<List<Profile>> GetAllUsersAsync();
    Task<(bool Success, string Message)> CreateUserAsync(string email, string fullName, string role);
    Task<(bool Success, string Message)> UpdateUserRoleAsync(string userId, string newRole);
    Task<(bool Success, string Message)> ToggleUserActiveAsync(string userId, bool isActive);
    Task<(bool Success, string Message)> DeleteUserAsync(string userId);

    // ── Password / First Login ──
    Task<bool?> CheckFirstLoginStatusAsync(string email);
    Task<(bool Success, string Message)> SetFirstPasswordViaAdminAsync(string email, string newPassword);
    Task<(bool Success, string Message)> ChangePasswordAsync(string newPassword);

    // ── Maintenance Sessions ──
    Task<MaintenanceSession> StartMaintenanceAsync(int machineId, string? technicianId);
    Task EndMaintenanceAsync(MaintenanceSession session);
    Task<MaintenanceSession?> GetActiveMaintenanceAsync(int machineId);
    Task<List<MaintenanceSession>> GetMaintenanceHistoryAsync(int? machineId = null);
}
