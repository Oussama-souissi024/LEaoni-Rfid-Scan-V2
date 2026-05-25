# 🗄️ SQLite — Mode Offline (Version Test Sans Synchronisation)

> **Objectif** : Créer une version de test 100% offline de LeoniRFID utilisant SQLite comme stockage local.  
> **Pas de synchronisation** avec Supabase pour le moment — on valide d'abord que le scan Zebra + stockage local fonctionne correctement.

---

## 🔑 Compte Admin Par Défaut

Un profil administrateur est pré-configuré **à la fois dans Supabase et dans SQLite** pour garantir un accès immédiat :

| Champ | Valeur |
|-------|--------|
| **Email** | `Admin@leoni.com` |
| **Mot de passe** | `Admin@1234` |
| **Rôle** | `Admin` |
| **Nom complet** | `Administrateur LEONI` |

### Script SQL Supabase (à exécuter une seule fois)

```sql
-- 1. Créer l'utilisateur dans auth.users
INSERT INTO auth.users (id, email, encrypted_password, email_confirmed_at, role, aud, created_at, updated_at)
VALUES (
    gen_random_uuid(),
    'Admin@leoni.com',
    crypt('Admin@1234', gen_salt('bf')),
    now(),
    'authenticated',
    'authenticated',
    now(),
    now()
);

-- 2. Créer le profil correspondant
INSERT INTO public.profiles (id, full_name, role, is_active, must_change_password)
SELECT id, 'Administrateur LEONI', 'Admin', true, false
FROM auth.users
WHERE email = 'Admin@leoni.com';
```

> **⚠️ Ce compte sert pour les tests et la démonstration.** En production, changer le mot de passe immédiatement.

---

## 📋 Checklist Globale

| # | Étape | Statut |
|---|-------|--------|
| 1 | Installer les packages NuGet | ⬜ |
| 2 | Créer les modèles SQLite locaux | ⬜ |
| 3 | Créer `SqliteDatabaseService` | ⬜ |
| 4 | Créer `IDataService` (interface commune) | ⬜ |
| 5 | Adapter `SupabaseService` → implémenter `IDataService` | ⬜ |
| 6 | Créer `SqliteDataService` → implémenter `IDataService` | ⬜ |
| 7 | Modifier `MauiProgram.cs` (switch online/offline) | ⬜ |
| 8 | Configurer DataWedge sur le Zebra MC3300x | ⬜ |
| 9 | Seed de données de test dans SQLite | ⬜ |
| 10 | Tester le workflow complet offline | ⬜ |

---

## 🏗️ Architecture Offline

```
┌─────────────────────────────────────────────────┐
│                   .NET MAUI App                  │
├──────────┬──────────────────────────────────────┤
│  Views   │  ViewModels (inchangés)              │
│  (XAML)  │  Utilisent IDataService              │
├──────────┴──────────────────────────────────────┤
│              IDataService (interface)            │
├─────────────────┬───────────────────────────────┤
│ SupabaseService │  SqliteDataService            │
│ (mode online)   │  (mode offline — SQLite)      │
├─────────────────┴───────────────────────────────┤
│  Zebra MC3300x → DataWedge → BroadcastReceiver  │
│  (IRfidService — inchangé)                      │
└─────────────────────────────────────────────────┘
```

---

## Étape 1 — Packages NuGet

Ajouter dans `LeoniRFID.csproj` :

```xml
<PackageReference Include="sqlite-net-pcl" Version="1.9.172" />
<PackageReference Include="SQLitePCLRaw.bundle_green" Version="2.1.10" />
```

> **⚠️ Important pour Zebra** : Le projet a déjà `<EmbedAssembliesIntoApk>true</EmbedAssembliesIntoApk>` — c'est nécessaire pour que les binaires natifs SQLite soient inclus dans l'APK.

---

## Étape 2 — Modèles SQLite Locaux

Créer le dossier `Models/Local/` avec des modèles décorés pour `sqlite-net-pcl`.

### `Models/Local/LocalMachine.cs`

```csharp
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

    // Conversion vers le modèle existant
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
```

### `Models/Local/LocalScanEvent.cs`

```csharp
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

    public ScanEvent ToModel() => new()
    {
        Id = Id, TagId = TagId, MachineId = MachineId,
        UserId = UserId, EventType = EventType,
        Timestamp = Timestamp, Notes = Notes
    };

    public static LocalScanEvent FromModel(ScanEvent e) => new()
    {
        Id = e.Id, TagId = e.TagId, MachineId = e.MachineId,
        UserId = e.UserId, EventType = e.EventType,
        Timestamp = e.Timestamp, Notes = e.Notes
    };
}
```

### `Models/Local/LocalMaintenanceSession.cs`

```csharp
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
```

### `Models/Local/LocalProfile.cs`

```csharp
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
    public string Password { get; set; } = string.Empty; // Hash simple pour le mode offline
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Profile ToModel() => new()
    {
        Id = Id, FullName = FullName, Role = Role,
        IsActive = IsActive, MustChangePassword = MustChangePassword,
        CreatedAt = CreatedAt
    };
}
```

### `Models/Local/LocalDepartment.cs`

```csharp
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
}
```

---

## Étape 3 — `SqliteDatabaseService`

Créer `Services/SqliteDatabaseService.cs` :

```csharp
using SQLite;
using LeoniRFID.Models.Local;

namespace LeoniRFID.Services;

public class SqliteDatabaseService
{
    private SQLiteAsyncConnection? _db;

    private const string DbName = "leoni_rfid_offline.db3";

    private const SQLiteOpenFlags Flags =
        SQLiteOpenFlags.ReadWrite |
        SQLiteOpenFlags.Create |
        SQLiteOpenFlags.SharedCache;

    private static string DbPath =>
        Path.Combine(FileSystem.AppDataDirectory, DbName);

    public async Task InitializeAsync()
    {
        if (_db is not null) return;

        _db = new SQLiteAsyncConnection(DbPath, Flags);

        await _db.CreateTableAsync<LocalMachine>();
        await _db.CreateTableAsync<LocalScanEvent>();
        await _db.CreateTableAsync<LocalMaintenanceSession>();
        await _db.CreateTableAsync<LocalProfile>();
        await _db.CreateTableAsync<LocalDepartment>();
    }

    public SQLiteAsyncConnection Database =>
        _db ?? throw new InvalidOperationException("Database not initialized. Call InitializeAsync() first.");

    // ── MACHINES ──
    public async Task<List<LocalMachine>> GetAllMachinesAsync()
    {
        await InitializeAsync();
        return await _db!.Table<LocalMachine>().ToListAsync();
    }

    public async Task<LocalMachine?> GetMachineByTagAsync(string tagRef)
    {
        await InitializeAsync();
        return await _db!.Table<LocalMachine>()
            .Where(m => m.TagReference == tagRef)
            .FirstOrDefaultAsync();
    }

    public async Task<LocalMachine?> GetMachineByIdAsync(int id)
    {
        await InitializeAsync();
        return await _db!.FindAsync<LocalMachine>(id);
    }

    public async Task<int> SaveMachineAsync(LocalMachine machine)
    {
        await InitializeAsync();
        machine.LastUpdated = DateTime.UtcNow;
        if (machine.Id == 0)
            return await _db!.InsertAsync(machine);
        else
            return await _db!.UpdateAsync(machine);
    }

    public async Task DeleteMachineAsync(int id)
    {
        await InitializeAsync();
        await _db!.DeleteAsync<LocalMachine>(id);
    }

    // ── SCAN EVENTS ──
    public async Task<int> SaveScanEventAsync(LocalScanEvent scanEvent)
    {
        await InitializeAsync();
        return await _db!.InsertAsync(scanEvent);
    }

    public async Task<List<LocalScanEvent>> GetRecentEventsAsync(int count = 20)
    {
        await InitializeAsync();
        return await _db!.Table<LocalScanEvent>()
            .OrderByDescending(e => e.Timestamp)
            .Take(count)
            .ToListAsync();
    }

    // ── MAINTENANCE ──
    public async Task<int> SaveMaintenanceSessionAsync(LocalMaintenanceSession session)
    {
        await InitializeAsync();
        if (session.Id == 0)
            return await _db!.InsertAsync(session);
        else
            return await _db!.UpdateAsync(session);
    }

    public async Task<LocalMaintenanceSession?> GetActiveMaintenanceAsync(int machineId)
    {
        await InitializeAsync();
        return await _db!.Table<LocalMaintenanceSession>()
            .Where(s => s.MachineId == machineId && s.EndedAt == null)
            .FirstOrDefaultAsync();
    }

    public async Task<List<LocalMaintenanceSession>> GetMaintenanceHistoryAsync(int? machineId = null)
    {
        await InitializeAsync();
        var query = _db!.Table<LocalMaintenanceSession>()
            .OrderByDescending(s => s.StartedAt);

        if (machineId.HasValue)
            return await query.Where(s => s.MachineId == machineId.Value).ToListAsync();

        return await query.ToListAsync();
    }

    // ── PROFILES ──
    public async Task<LocalProfile?> GetProfileAsync(string id)
    {
        await InitializeAsync();
        return await _db!.FindAsync<LocalProfile>(id);
    }

    public async Task<List<LocalProfile>> GetAllProfilesAsync()
    {
        await InitializeAsync();
        return await _db!.Table<LocalProfile>().ToListAsync();
    }

    public async Task SaveProfileAsync(LocalProfile profile)
    {
        await InitializeAsync();
        var existing = await _db!.FindAsync<LocalProfile>(profile.Id);
        if (existing is null)
            await _db!.InsertAsync(profile);
        else
            await _db!.UpdateAsync(profile);
    }

    // ── DEPARTMENTS ──
    public async Task<List<LocalDepartment>> GetDepartmentsAsync()
    {
        await InitializeAsync();
        return await _db!.Table<LocalDepartment>().ToListAsync();
    }

    public async Task SaveDepartmentAsync(LocalDepartment dept)
    {
        await InitializeAsync();
        if (dept.Id == 0)
            await _db!.InsertAsync(dept);
        else
            await _db!.UpdateAsync(dept);
    }

    // ── SEED DATA (pour les tests) ──
    public async Task SeedTestDataAsync()
    {
        await InitializeAsync();

        // Ne pas re-seeder si des données existent déjà
        var count = await _db!.Table<LocalMachine>().CountAsync();
        if (count > 0) return;

        // ── Profil Admin par défaut (miroir du compte Supabase) ──
        await SaveProfileAsync(new LocalProfile
        {
            Id = "offline-admin-001",
            Email = "Admin@leoni.com",
            Password = "Admin@1234",
            FullName = "Administrateur LEONI",
            Role = "Admin",
            IsActive = true,
            MustChangePassword = false
        });

        // ── Profils de test supplémentaires ──
        await SaveProfileAsync(new LocalProfile
        {
            Id = "offline-tech-001",
            Email = "tech@leoni.com",
            Password = "Tech@1234",
            FullName = "Technicien Test",
            Role = "Technician",
            IsActive = true,
            MustChangePassword = false
        });

        await SaveProfileAsync(new LocalProfile
        {
            Id = "offline-maint-001",
            Email = "maint@leoni.com",
            Password = "Maint@1234",
            FullName = "Agent Maintenance Test",
            Role = "Maintenance",
            IsActive = true,
            MustChangePassword = false
        });

        // Départements
        var depts = new[] { ("MH", "Mateur Haut"), ("SB", "Sousse Bab"), ("LTN1", "LEONI TN 1") };
        foreach (var (code, name) in depts)
        {
            await _db!.InsertAsync(new LocalDepartment { Code = code, Name = name });
        }

        // Machines de test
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
```

---

## Étape 4 — Modifier `MauiProgram.cs`

Ajouter un flag dans `Constants.cs` :

```csharp
// ── Mode Offline (SQLite) ──
public const bool UseOfflineMode = true; // Mettre à false pour revenir à Supabase
```

Modifier `MauiProgram.cs` pour enregistrer le bon service :

```csharp
// ── Services ──
builder.Services.AddSingleton<SqliteDatabaseService>();

if (Constants.UseOfflineMode)
{
    // Mode offline : les ViewModels reçoivent SqliteDataService
    // (à créer — wrapper qui expose la même API que SupabaseService)
}
else
{
    builder.Services.AddSingleton<SupabaseService>();
}

// Le service RFID reste IDENTIQUE (DataWedge fonctionne sans réseau)
builder.Services.AddSingleton<IRfidService, RfidService>();
```

---

## Étape 5 — Configuration DataWedge (Zebra MC3300x)

> **⚠️ C'est la configuration la plus critique.** Le scan RFID passe par DataWedge, pas par le SDK Zebra directement. Le mode offline ne change RIEN à cette configuration — DataWedge fonctionne en local sur l'appareil.

### Configuration requise sur le Zebra

| Paramètre | Valeur |
|-----------|--------|
| **Profil** | Créer un profil dédié `LeoniRFID_Offline` |
| **Associated App** | `com.leoni.rfid.production` / `*` |
| **RFID Input** | ✅ Enabled |
| **RFID Hardware Key** | `Gun trigger` |
| **Barcode Input** | ❌ Disabled (optionnel) |
| **Keystroke Output** | ❌ Disabled |
| **Intent Output** | ✅ Enabled |
| **Intent Action** | `com.symbol.datawedge.api.ACTION` |
| **Intent Delivery** | `Broadcast intent` |
| **Extra Data** | `com.symbol.datawedge.data_string` (EPC) |

### Vérification dans le code existant

Le `BroadcastReceiver` existant dans `Platforms/Android/DataWedgeIntentReceiver.cs` utilise :
- Action : `com.symbol.datawedge.api.ACTION`
- Extra : `com.symbol.datawedge.data_string`

Ces valeurs correspondent à ce qui est défini dans `Constants.cs` :

```csharp
public const string DataWedgeAction  = "com.symbol.datawedge.api.ACTION";
public const string DataWedgeEpcData = "com.symbol.datawedge.data_string";
```

### ⚡ Point clé : DataWedge fonctionne SANS réseau

```
┌──────────────┐     Intent (local)     ┌─────────────────────┐
│ Zebra MC3300x│ ───────────────────── → │ BroadcastReceiver   │
│ RFID Reader  │  com.symbol.datawedge  │ (Android natif)     │
│ + DataWedge  │  .data_string = EPC    │                     │
└──────────────┘                        ├─────────────────────┤
                                        │ RfidService         │
                                        │ TagScanned event    │
                                        ├─────────────────────┤
                                        │ ScanViewModel       │
                                        │ → SQLite INSERT     │
                                        └─────────────────────┘
```

> **Aucune modification** nécessaire sur `RfidService.cs` ni `DataWedgeIntentReceiver.cs` — le scan matériel est 100% local.

---

## Étape 6 — Workflow de Test Offline

### 6.1 Login Offline (email + mot de passe)

Le login offline utilise **les mêmes champs que le login Supabase** (email + password) mais vérifie directement dans SQLite :

```csharp
// Dans SqliteDataService — login offline avec email/password
public async Task<(bool Success, string Message)> LoginOfflineAsync(string email, string password)
{
    await _sqliteDb.InitializeAsync();
    var profiles = await _sqliteDb.GetAllProfilesAsync();
    var match = profiles.FirstOrDefault(p =>
        string.Equals(p.Email, email, StringComparison.OrdinalIgnoreCase));

    if (match is null)
        return (false, "Utilisateur non trouvé en mode offline.");

    if (match.Password != password)
        return (false, "Mot de passe incorrect.");

    if (!match.IsActive)
        return (false, "Compte désactivé.");

    _currentProfile = match.ToModel();
    return (true, $"Connecté en mode offline : {match.FullName}");
}
```

### 6.2 Comptes de test disponibles

| Email | Mot de passe | Rôle | Accès |
|-------|-------------|------|-------|
| `Admin@leoni.com` | `Admin@1234` | Admin | Accès complet (scan, maintenance, users, départements) |
| `tech@leoni.com` | `Tech@1234` | Technician | Scan, dashboard, rapports |
| `maint@leoni.com` | `Maint@1234` | Maintenance | Scan, maintenance, rapports |

### 6.3 Scénario de test complet

```
1. Lancer l'app sur le Zebra MC3300x (SANS WiFi)
2. Login → Admin@leoni.com / Admin@1234
3. Aller sur la page Scan
4. Appuyer sur le trigger RFID du Zebra
5. DataWedge envoie le code EPC via Intent
6. L'app cherche le tag dans SQLite (au lieu de Supabase)
7. Si trouvé → affiche les détails de la machine
8. Si non trouvé → propose de créer la machine (INSERT SQLite)
9. Changer le statut → Active → Defect (UPDATE SQLite)
10. Vérifier dans la page Dashboard → statistiques depuis SQLite
```

---

## 📦 Résumé des fichiers à créer / modifier

### Nouveaux fichiers (7)

| Fichier | Description |
|---------|-------------|
| `Models/Local/LocalMachine.cs` | Modèle SQLite pour machines |
| `Models/Local/LocalScanEvent.cs` | Modèle SQLite pour événements scan |
| `Models/Local/LocalMaintenanceSession.cs` | Modèle SQLite pour sessions maintenance |
| `Models/Local/LocalProfile.cs` | Modèle SQLite pour profils utilisateurs |
| `Models/Local/LocalDepartment.cs` | Modèle SQLite pour départements |
| `Services/SqliteDatabaseService.cs` | Accès SQLite (CRUD complet) |
| `Revision-PFE/Sqlite.md` | Ce document |

### Fichiers à modifier (2)

| Fichier | Modification |
|---------|-------------|
| `LeoniRFID.csproj` | Ajouter `sqlite-net-pcl` + `SQLitePCLRaw.bundle_green` |
| `Helpers/Constants.cs` | Ajouter `UseOfflineMode = true` |

### Fichiers INCHANGÉS (critiques)

| Fichier | Pourquoi |
|---------|----------|
| `Services/RfidService.cs` | DataWedge fonctionne en local — aucun réseau nécessaire |
| `Services/IRfidService.cs` | Interface inchangée |
| `Platforms/Android/DataWedgeIntentReceiver.cs` | BroadcastReceiver inchangé |
| Tous les fichiers `Views/*.xaml` | Les vues restent identiques |

---

## ⚠️ Notes Importantes — Zebra MC3300x

### 1. DataWedge vs SDK RFID Zebra

| Approche | Avantages | Inconvénients |
|----------|-----------|---------------|
| **DataWedge** (notre choix) | Simple, pas de SDK lourd, fonctionne via Intents | Pas de contrôle avancé (puissance, filtres) |
| **SDK RFID Zebra (API3)** | Contrôle total, inventaire multi-tags | SDK natif Java/Kotlin, binding complexe |

Notre app utilise **DataWedge** — c'est le bon choix pour le mode offline car :
- Pas de dépendance réseau
- Configuration sur l'appareil uniquement
- Le `BroadcastReceiver` existant fonctionne tel quel

### 2. Problèmes connus sur MC3300x

- **Conflit d'apps** : Si `123RFID Mobile` ou `RFDemo` tourne en background, ils peuvent bloquer le lecteur RFID. Fermer ces apps avant de tester.
- **Trigger RFID** : Le hardware key doit être configuré en `Gun trigger` dans DataWedge pour que le bouton physique déclenche le scan RFID.
- **Mémoire** : SQLite sur `FileSystem.AppDataDirectory` est dans le stockage interne de l'app — pas besoin de permissions spéciales.

### 3. Chemin de la base SQLite sur le Zebra

```
/data/data/com.leoni.rfid.production/files/leoni_rfid_offline.db3
```

Ce chemin est automatiquement géré par `FileSystem.AppDataDirectory` de .NET MAUI.

---

## 🔜 Prochaines étapes (hors scope actuel)

| Étape | Description | Priorité |
|-------|-------------|----------|
| Sync bidirectionnelle | SQLite ↔ Supabase quand le WiFi revient | Haute |
| Table `pending_changes` | Outbox pattern pour les modifications offline | Haute |
| Détection réseau | `Connectivity.Current.NetworkAccess` pour switch auto | Moyenne |
| Chiffrement SQLite | `SQLCipher` pour protéger les données locales | Basse |
