using System.Security.Cryptography;
using System.Text;
using LeoniRFID.Models;
using LeoniRFID.Models.Local;
using SQLite;

namespace LeoniRFID.Services;

/// <summary>
/// 🎓 Pédagogie PFE : Service de données offline (SQLite)
/// Implémente IDataService pour permettre le fonctionnement 100% offline
/// de l'application sur le Zebra MC3300x sans connexion réseau.
/// </summary>
public class SqliteDataService : IDataService
{
    private SQLiteAsyncConnection? _db;
    private Profile? _currentProfile;

    private const string DbName = "leoni_rfid_offline.db3";
    private const SQLiteOpenFlags Flags =
        SQLiteOpenFlags.ReadWrite |
        SQLiteOpenFlags.Create |
        SQLiteOpenFlags.SharedCache;

    private static string DbPath =>
        Path.Combine(FileSystem.AppDataDirectory, DbName);

    // ══════════════════════════════════════════════════════════════════════
    //  AUTH / SESSION
    // ══════════════════════════════════════════════════════════════════════

    public Profile? CurrentProfile => _currentProfile;
    public bool IsAuthenticated => _currentProfile is not null;
    public bool IsAdmin => _currentProfile?.Role == "Admin";
    public bool IsMaintenance => _currentProfile?.Role == "Maintenance";
    public bool IsTechnician => _currentProfile?.Role == "Technician";

    public async Task InitializeAsync()
    {
        if (_db is not null) return;

        _db = new SQLiteAsyncConnection(DbPath, Flags);

        await _db.CreateTableAsync<LocalMachine>();
        await _db.CreateTableAsync<LocalScanEvent>();
        await _db.CreateTableAsync<LocalMaintenanceSession>();
        await _db.CreateTableAsync<LocalProfile>();
        await _db.CreateTableAsync<LocalDepartment>();

        // Seed les données de test au premier lancement
        await SeedTestDataAsync();
    }

    private static string HashPassword(string password)
    {
        var salt = new byte[16];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(salt);
        using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 100_000, HashAlgorithmName.SHA256);
        var hash = pbkdf2.GetBytes(32);
        var combined = new byte[16 + 32];
        Buffer.BlockCopy(salt, 0, combined, 0, 16);
        Buffer.BlockCopy(hash, 0, combined, 16, 32);
        return Convert.ToBase64String(combined);
    }

    private static bool VerifyPassword(string password, string storedHash)
    {
        var combined = Convert.FromBase64String(storedHash);
        if (combined.Length != 48) return false;
        var salt = new byte[16];
        Buffer.BlockCopy(combined, 0, salt, 0, 16);
        using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 100_000, HashAlgorithmName.SHA256);
        var hash = pbkdf2.GetBytes(32);
        return CryptographicOperations.FixedTimeEquals(
            hash, combined.AsSpan(16, 32));
    }

    public async Task<(bool Success, string Message)> LoginAsync(string email, string password)
    {
        try
        {
            await InitializeAsync();
            var profiles = await _db!.Table<LocalProfile>().ToListAsync();
            var match = profiles.FirstOrDefault(p =>
                string.Equals(p.Email, email, StringComparison.OrdinalIgnoreCase));

            if (match is null)
                return (false, "Identifiants incorrects.");

            if (!VerifyPassword(password, match.Password))
                return (false, "Identifiants incorrects.");

            if (!match.IsActive)
                return (false, "Compte désactivé. Contactez l'administrateur.");

            _currentProfile = match.ToModel();
            return (true, $"✅ Connecté (mode offline) : {match.FullName}");
        }
        catch (Exception ex)
        {
            return (false, "Erreur d'authentification.");
        }
    }

    public Task LogoutAsync()
    {
        _currentProfile = null;
        return Task.CompletedTask;
    }

    public async Task<bool> TryRestoreSessionAsync()
    {
        // Pas de session persistante en mode offline test
        return false;
    }

    // ══════════════════════════════════════════════════════════════════════
    //  MACHINES
    // ══════════════════════════════════════════════════════════════════════

    public async Task<List<Machine>> GetAllMachinesAsync()
    {
        await InitializeAsync();
        var local = await _db!.Table<LocalMachine>().ToListAsync();
        return local.Select(m => m.ToModel()).ToList();
    }

    public async Task<List<Machine>> GetMachinesByPlantAsync(string plant)
    {
        await InitializeAsync();
        var local = await _db!.Table<LocalMachine>()
            .Where(m => m.Plant == plant).ToListAsync();
        return local.Select(m => m.ToModel()).ToList();
    }

    public Task<List<Machine>> GetMachinesByDepartmentAsync(string dept)
        => GetMachinesByPlantAsync(dept);

    public async Task<Machine?> GetMachineByTagReferenceAsync(string tagRef)
    {
        await InitializeAsync();
        var local = await _db!.Table<LocalMachine>()
            .Where(m => m.TagReference == tagRef)
            .FirstOrDefaultAsync();
        return local?.ToModel();
    }

    public Task<Machine?> GetMachineByTagIdAsync(string tagId)
        => GetMachineByTagReferenceAsync(tagId);

    public async Task<Machine?> GetMachineByIdAsync(int id)
    {
        await InitializeAsync();
        var local = await _db!.FindAsync<LocalMachine>(id);
        return local?.ToModel();
    }

    public async Task SaveMachineAsync(Machine machine)
    {
        await InitializeAsync();
        machine.LastUpdated = DateTime.UtcNow;
        var local = LocalMachine.FromModel(machine);
        if (local.Id == 0)
        {
            await _db!.InsertAsync(local);
            machine.Id = local.Id;
        }
        else
            await _db!.UpdateAsync(local);
    }

    public async Task DeleteMachineAsync(Machine machine)
    {
        await InitializeAsync();
        await _db!.DeleteAsync<LocalMachine>(machine.Id);
    }

    public async Task BulkInsertMachinesAsync(List<Machine> machines)
    {
        await InitializeAsync();
        var locals = machines.Select(m =>
        {
            m.LastUpdated = DateTime.UtcNow;
            return LocalMachine.FromModel(m);
        }).ToList();
        await _db!.InsertAllAsync(locals);
    }

    // ══════════════════════════════════════════════════════════════════════
    //  SCAN EVENTS
    // ══════════════════════════════════════════════════════════════════════

    public async Task SaveScanEventAsync(ScanEvent scanEvent)
    {
        await InitializeAsync();
        await _db!.InsertAsync(LocalScanEvent.FromModel(scanEvent));
    }

    public async Task<List<ScanEvent>> GetRecentEventsAsync(int count = 20)
    {
        await InitializeAsync();
        var local = await _db!.Table<LocalScanEvent>()
            .OrderByDescending(e => e.Timestamp)
            .Take(count)
            .ToListAsync();
        return local.Select(e => e.ToModel()).ToList();
    }

    public async Task<List<ScanEvent>> GetEventsByMachineAsync(int machineId)
    {
        await InitializeAsync();
        var local = await _db!.Table<LocalScanEvent>()
            .Where(e => e.MachineId == machineId)
            .OrderByDescending(e => e.Timestamp)
            .ToListAsync();
        return local.Select(e => e.ToModel()).ToList();
    }

    // ══════════════════════════════════════════════════════════════════════
    //  DEPARTMENTS
    // ══════════════════════════════════════════════════════════════════════

    public async Task<List<Department>> GetDepartmentsAsync()
    {
        await InitializeAsync();
        var local = await _db!.Table<LocalDepartment>().ToListAsync();
        return local.Select(d => d.ToModel()).ToList();
    }

    public async Task SaveDepartmentAsync(Department department)
    {
        await InitializeAsync();
        var local = LocalDepartment.FromModel(department);
        if (local.Id == 0)
            await _db!.InsertAsync(local);
        else
            await _db!.UpdateAsync(local);
    }

    public async Task DeleteDepartmentAsync(Department department)
    {
        await InitializeAsync();
        await _db!.DeleteAsync<LocalDepartment>(department.Id);
    }

    // ══════════════════════════════════════════════════════════════════════
    //  USER MANAGEMENT
    // ══════════════════════════════════════════════════════════════════════

    public async Task<List<Profile>> GetAllProfilesAsync()
    {
        await InitializeAsync();
        var local = await _db!.Table<LocalProfile>().ToListAsync();
        return local.Select(p => p.ToModel()).ToList();
    }

    public async Task<List<Profile>> GetAllUsersAsync()
        => await GetAllProfilesAsync();

    public async Task<(bool Success, string Message)> CreateUserAsync(
        string email, string fullName, string role)
    {
        try
        {
            await InitializeAsync();
            var id = $"offline-{Guid.NewGuid():N}";
            var tempPassword = Guid.NewGuid().ToString("N")[..12] + "A1!";
            await _db!.InsertAsync(new LocalProfile
            {
                Id = id,
                Email = email,
                Password = HashPassword(tempPassword),
                FullName = fullName,
                Role = role,
                IsActive = true,
                MustChangePassword = true
            });
            return (true, $"✅ Compte créé pour {email} — le mot de passe temporaire doit être communiqué à l'utilisateur.");
        }
        catch (Exception ex)
        {
            return (false, "Erreur lors de la création du compte.");
        }
    }

    public async Task<(bool Success, string Message)> UpdateUserRoleAsync(
        string userId, string newRole)
    {
        try
        {
            await InitializeAsync();
            var profile = await _db!.FindAsync<LocalProfile>(userId);
            if (profile is null) return (false, "Utilisateur non trouvé.");
            profile.Role = newRole;
            await _db!.UpdateAsync(profile);
            return (true, $"Rôle mis à jour : {newRole}");
        }
        catch (Exception ex)
        {
            return (false, $"Erreur : {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> ToggleUserActiveAsync(
        string userId, bool isActive)
    {
        try
        {
            await InitializeAsync();
            var profile = await _db!.FindAsync<LocalProfile>(userId);
            if (profile is null) return (false, "Utilisateur non trouvé.");
            profile.IsActive = isActive;
            await _db!.UpdateAsync(profile);
            return (true, isActive ? "✅ Compte activé" : "❌ Compte désactivé");
        }
        catch (Exception ex)
        {
            return (false, $"Erreur : {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> DeleteUserAsync(string userId)
    {
        try
        {
            await InitializeAsync();
            await _db!.DeleteAsync<LocalProfile>(userId);
            return (true, "🗑️ Compte supprimé.");
        }
        catch (Exception ex)
        {
            return (false, $"Erreur : {ex.Message}");
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  PASSWORD / FIRST LOGIN
    // ══════════════════════════════════════════════════════════════════════

    public async Task<bool?> CheckFirstLoginStatusAsync(string email)
    {
        await InitializeAsync();
        var profiles = await _db!.Table<LocalProfile>().ToListAsync();
        var match = profiles.FirstOrDefault(p =>
            string.Equals(p.Email, email, StringComparison.OrdinalIgnoreCase));
        return match?.MustChangePassword;
    }

    public async Task<(bool Success, string Message)> SetFirstPasswordViaAdminAsync(
        string email, string newPassword)
    {
        try
        {
            await InitializeAsync();
            var profiles = await _db!.Table<LocalProfile>().ToListAsync();
            var match = profiles.FirstOrDefault(p =>
                string.Equals(p.Email, email, StringComparison.OrdinalIgnoreCase));

            if (match is null) return (false, "Aucun compte trouvé.");
            if (!match.MustChangePassword)
                return (false, "⚠️ Vous avez déjà défini votre mot de passe.");

            match.Password = HashPassword(newPassword);
            match.MustChangePassword = false;
            await _db!.UpdateAsync(match);
            return (true, "✅ Mot de passe défini avec succès !");
        }
        catch (Exception ex)
        {
            return (false, "Erreur lors de la mise à jour du mot de passe.");
        }
    }

    public async Task<(bool Success, string Message)> ChangePasswordAsync(string newPassword)
    {
        try
        {
            if (_currentProfile is null) return (false, "Non connecté.");
            await InitializeAsync();
            var local = await _db!.FindAsync<LocalProfile>(_currentProfile.Id);
            if (local is null) return (false, "Profil non trouvé.");
            local.Password = HashPassword(newPassword);
            local.MustChangePassword = false;
            await _db!.UpdateAsync(local);
            _currentProfile.MustChangePassword = false;
            return (true, "✅ Mot de passe mis à jour !");
        }
        catch (Exception ex)
        {
            return (false, "Erreur lors de la mise à jour du mot de passe.");
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  MAINTENANCE SESSIONS
    // ══════════════════════════════════════════════════════════════════════

    public async Task<MaintenanceSession> StartMaintenanceAsync(int machineId, string? technicianId)
    {
        await InitializeAsync();
        var local = new LocalMaintenanceSession
        {
            MachineId = machineId,
            TechnicianId = technicianId,
            StartedAt = DateTime.UtcNow
        };
        await _db!.InsertAsync(local);
        return local.ToModel();
    }

    public async Task EndMaintenanceAsync(MaintenanceSession session)
    {
        await InitializeAsync();
        var local = await _db!.FindAsync<LocalMaintenanceSession>(session.Id);
        if (local is null) return;
        local.EndedAt = DateTime.UtcNow;
        var startUtc = local.StartedAt.ToUniversalTime();
        local.DurationMinutes = (local.EndedAt.Value - startUtc).TotalMinutes;
        local.Notes = session.Notes;
        await _db!.UpdateAsync(local);

        session.EndedAt = local.EndedAt;
        session.DurationMinutes = local.DurationMinutes;
    }

    public async Task<MaintenanceSession?> GetActiveMaintenanceAsync(int machineId)
    {
        try
        {
            await InitializeAsync();
            var local = await _db!.Table<LocalMaintenanceSession>()
                .Where(s => s.MachineId == machineId && s.EndedAt == null)
                .FirstOrDefaultAsync();
            return local?.ToModel();
        }
        catch { return null; }
    }

    public async Task<List<MaintenanceSession>> GetMaintenanceHistoryAsync(int? machineId = null)
    {
        await InitializeAsync();
        List<LocalMaintenanceSession> local;
        if (machineId.HasValue)
            local = await _db!.Table<LocalMaintenanceSession>()
                .Where(s => s.MachineId == machineId.Value)
                .OrderByDescending(s => s.StartedAt)
                .ToListAsync();
        else
            local = await _db!.Table<LocalMaintenanceSession>()
                .OrderByDescending(s => s.StartedAt)
                .ToListAsync();
        return local.Select(s => s.ToModel()).ToList();
    }

    // ══════════════════════════════════════════════════════════════════════
    //  SEED DATA
    // ══════════════════════════════════════════════════════════════════════

    private async Task SeedTestDataAsync()
    {
        var count = await _db!.Table<LocalProfile>().CountAsync();
        if (count > 0) return;

        // Default seed accounts — passwords are hashed and users must change on first login
        await _db!.InsertAsync(new LocalProfile
        {
            Id = "offline-admin-001",
            Email = "Admin@leoni.com",
            Password = HashPassword("ChangeMe!Admin1"),
            FullName = "Administrateur LEONI",
            Role = "Admin",
            IsActive = true,
            MustChangePassword = true
        });

        await _db!.InsertAsync(new LocalProfile
        {
            Id = "offline-tech-001",
            Email = "tech@leoni.com",
            Password = HashPassword("ChangeMe!Tech1"),
            FullName = "Technicien Test",
            Role = "Technician",
            IsActive = true,
            MustChangePassword = true
        });

        await _db!.InsertAsync(new LocalProfile
        {
            Id = "offline-maint-001",
            Email = "maint@leoni.com",
            Password = HashPassword("ChangeMe!Maint1"),
            FullName = "Agent Maintenance Test",
            Role = "Maintenance",
            IsActive = true,
            MustChangePassword = true
        });

        // ── Départements ──
        var depts = new[] { ("MH", "Mateur Haut"), ("SB", "Sousse Bab"), ("LTN1", "LEONI TN 1"),
                            ("LTN2", "LEONI TN 2"), ("LTN3", "LEONI TN 3"), ("MS", "Menzel Slim"), ("MN", "Menzel Nour") };
        foreach (var (code, name) in depts)
            await _db!.InsertAsync(new LocalDepartment { Code = code, Name = name });

        // ── Machines de test ──
        var machines = new[]
        {
            new LocalMachine { TagReference = "E200001234560000", StandardEquipmentName = "Presse Hydraulique A1", Plant = "MH", Area = "Zone A", SerialNumber = "SN-001", ImmobilisationNumber = "IMM-001", YearOfConstruction = 2020, EquipmentStatus = "Active" },
            new LocalMachine { TagReference = "E200001234560001", StandardEquipmentName = "Coupe-câble B2", Plant = "SB", Area = "Zone B", SerialNumber = "SN-002", ImmobilisationNumber = "IMM-002", YearOfConstruction = 2019, EquipmentStatus = "Active" },
            new LocalMachine { TagReference = "E200001234560002", StandardEquipmentName = "Moule Injection C3", Plant = "LTN1", Area = "Zone C", SerialNumber = "SN-003", ImmobilisationNumber = "IMM-003", YearOfConstruction = 2021, EquipmentStatus = "Defect" },
        };
        foreach (var m in machines)
            await _db!.InsertAsync(m);
    }
}
