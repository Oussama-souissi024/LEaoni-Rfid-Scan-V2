# 🗄️ SQLite — Mode 100% Offline avec Verrouillage Matériel

> **État actuel** : L'application fonctionne **exclusivement avec SQLite**. Supabase n'est plus utilisé.  
> **Scanner autorisé** : `MC3300R243465230219` (Zebra MC3300xR spécifique de l'usine LEONI).

---

## 🔑 Comptes utilisateurs pré-configurés

Au premier lancement, SQLite crée automatiquement ces comptes via le **Seed** :

| Email | Mot de passe | Rôle | Accès |
|-------|-------------|------|-------|
| `Admin@leoni.com` | `Admin@1234` | Admin | Accès complet (scan, maintenance, users, départements) |
| `tech@leoni.com` | `Tech@1234` | Technician | Scan, dashboard, rapports |
| `maint@leoni.com` | `Maint@1234` | Maintenance | Scan, maintenance, rapports |

> **⚠️ Ces comptes sont créés automatiquement** par `SqliteDataService.SeedTestDataAsync()` au premier lancement. Pas besoin de script SQL.

---

## 🏗️ Architecture actuelle (100% Offline)

```
┌─────────────────────────────────────────────────────────┐
│                   .NET MAUI App                          │
├──────────┬──────────────────────────────────────────────┤
│  Views   │  ViewModels                                  │
│  (XAML)  │  Utilisent IDataService + IRfidService       │
├──────────┴──────────────────────────────────────────────┤
│              IDataService (interface)                    │
├─────────────────────────────────────────────────────────┤
│  SqliteDataService (SEUL service de données)            │
│  → Stocke tout dans LeoniRFID.db3 sur le Zebra          │
├─────────────────────────────────────────────────────────┤
│  Zebra MC3300R243465230219 (seul appareil autorisé)     │
│  → DataWedge → BroadcastReceiver → RfidService          │
│  → Vérifie AllowedScannerId avant d'accepter le scan    │
└─────────────────────────────────────────────────────────┘
```

> 🎓 **Clé de l'architecture** : les ViewModels reçoivent `IDataService` par injection de dépendances. Ils ne savent pas si c'est SQLite ou Supabase derrière. C'est le principe **d'Inversion de Dépendances** (le "D" de SOLID).

---

## 📋 Ce qui a changé (par rapport à la version Supabase)

| Avant (Supabase) | Après (SQLite 100%) |
|-------------------|---------------------|
| `MauiProgram.cs` : switch `if (UseOfflineMode)` | `MauiProgram.cs` : directement `AddSingleton<IDataService, SqliteDataService>()` |
| `DataWedgeIntentReceiver` : accepte tous les scans | Vérifie `AllowedScannerId` avant d'accepter |
| `TagReceived` : envoie juste le tag (string) | Envoie un tuple `(string Tag, string ScannerId)` |
| `ScanEvent` : pas de champ ScannerId | Nouveau champ `ScannerId` pour traçabilité matérielle |
| Données sur le réseau (Supabase Cloud/Local) | Données 100% locales dans `/data/data/.../LeoniRFID.db3` |

---

## Étape 1 — Packages NuGet

Dans `LeoniRFID.csproj` :

```xml
<PackageReference Include="sqlite-net-pcl" Version="1.9.172" />
<PackageReference Include="SQLitePCLRaw.bundle_green" Version="2.1.10" />
```

> **⚠️ Important pour Zebra** : Le projet a `<EmbedAssembliesIntoApk>true</EmbedAssembliesIntoApk>` — nécessaire pour que les binaires natifs SQLite soient inclus dans l'APK.

---

## Étape 2 — Constants.cs (Verrouillage matériel)

```csharp
namespace LeoniRFID.Helpers;

public static class Constants
{
    // ── IDENTIFIANT MATÉRIEL DU LECTEUR ZEBRA ──
    // Seul CE scanner spécifique peut utiliser l'application.
    // Tout autre appareil verra ses scans ignorés silencieusement.
    public const string AllowedScannerId = "MC3300R243465230219";

    // (Supabase URLs conservés pour historique, NON UTILISÉS)
    public const string SupabaseUrl = "http://192.168.1.122:8000";
    public const string SupabaseAnonKey = "eyJ...";
    public const string SupabaseServiceRoleKey = "eyJ...";

    // ── Rôles, Statuts, Plants, DataWedge... (inchangés) ──
    // ...

    // ── Mode Offline (toujours true maintenant) ──
    public const bool UseOfflineMode = true;
}
```

### 🎓 D'où vient l'ID `MC3300R243465230219` ?

C'est l'identifiant unique du terminal Zebra visible dans l'app **123RFID Mobile** (onglet Readers → Connected Readers). Chaque Zebra a un ID différent. On le récupère dans le code via :

```csharp
string currentScannerId = Microsoft.Maui.Devices.DeviceInfo.Current.Name;
// Sur notre Zebra → retourne "MC3300R243465230219"
```

---

## Étape 3 — Modèles SQLite Locaux (`Models/Local/`)

Chaque table Supabase a un équivalent local avec les attributs `sqlite-net-pcl` :

### Différence entre les attributs Supabase et SQLite :

```csharp
// ── MODÈLE SUPABASE (Postgrest) ──
[Table("machines")]               // ← attribut Postgrest.Attributes
public class Machine : BaseModel  // ← hérite de BaseModel (Postgrest)
{
    [PrimaryKey("id", false)]     // ← PrimaryKey Postgrest (non auto-incrémenté côté client)
    public int Id { get; set; }

    [Column("tag_reference")]     // ← nom de la colonne PostgreSQL
    public string TagReference { get; set; }
}

// ── MODÈLE SQLITE LOCAL ──
[Table("machines")]               // ← attribut SQLite (même nom)
public class LocalMachine         // ← PAS de BaseModel
{
    [PrimaryKey, AutoIncrement]   // ← PrimaryKey SQLite (auto-incrémenté localement)
    public int Id { get; set; }

    [Indexed]                     // ← Index SQLite pour accélérer les recherches
    public string TagReference { get; set; }
}
```

### Les 5 modèles locaux :

| Modèle Local | Table SQLite | Champs clés |
|-------------|-------------|-------------|
| `LocalMachine` | `machines` | TagReference, StandardEquipmentName, Plant, Area, EquipmentStatus |
| `LocalScanEvent` | `scan_events` | TagId, MachineId, UserId, EventType, **ScannerId** |
| `LocalMaintenanceSession` | `maintenance_sessions` | MachineId, TechnicianId, StartedAt, EndedAt, DurationMinutes |
| `LocalProfile` | `profiles` | Id, Email, **Password**, FullName, Role, IsActive |
| `LocalDepartment` | `departments` | Code, Name, Description |

> 🎓 **Notez le champ `ScannerId`** dans `LocalScanEvent` : il enregistre **quel scanner physique** a effectué le scan. C'est la traçabilité matérielle.

### Méthodes de conversion `ToModel()` / `FromModel()` :

Chaque modèle local possède deux méthodes pour convertir entre le modèle Supabase (utilisé par les ViewModels) et le modèle SQLite (utilisé par la DB locale) :

```csharp
// LocalScanEvent.cs
public ScanEvent ToModel() => new()
{
    Id = Id, TagId = TagId, MachineId = MachineId,
    UserId = UserId, EventType = EventType,
    Timestamp = Timestamp, Notes = Notes,
    ScannerId = ScannerId   // ← nouveau champ
};

public static LocalScanEvent FromModel(ScanEvent e) => new()
{
    Id = e.Id, TagId = e.TagId, MachineId = e.MachineId,
    UserId = e.UserId, EventType = e.EventType,
    Timestamp = e.Timestamp, Notes = e.Notes,
    ScannerId = e.ScannerId   // ← nouveau champ
};
```

---

## Étape 4 — `IDataService` (Interface commune)

L'interface qui abstrait l'accès aux données. Les ViewModels ne connaissent QUE cette interface :

```csharp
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

    // ── Machines ──
    Task<List<Machine>> GetAllMachinesAsync();
    Task<Machine?> GetMachineByTagReferenceAsync(string tagRef);
    Task SaveMachineAsync(Machine machine);
    Task DeleteMachineAsync(Machine machine);

    // ── Scan Events ──
    Task SaveScanEventAsync(ScanEvent scanEvent);
    Task<List<ScanEvent>> GetRecentEventsAsync(int count = 20);

    // ── Departments, Users, Maintenance... ──
    // (voir le fichier complet dans Services/IDataService.cs)
}
```

---

## Étape 5 — `SqliteDataService` (Implémentation)

C'est le **cœur** de l'architecture offline. Il implémente `IDataService` avec SQLite :

### Initialisation et Seed :

```csharp
public async Task InitializeAsync()
{
    if (_db is not null) return;    // Ne s'exécute qu'une seule fois

    _db = new SQLiteAsyncConnection(DbPath, Flags);

    // Créer les tables (si elles n'existent pas)
    await _db.CreateTableAsync<LocalMachine>();
    await _db.CreateTableAsync<LocalScanEvent>();
    await _db.CreateTableAsync<LocalMaintenanceSession>();
    await _db.CreateTableAsync<LocalProfile>();
    await _db.CreateTableAsync<LocalDepartment>();

    // Seed les données de test au PREMIER lancement
    await SeedTestDataAsync();
}
```

### Login offline (email + mot de passe) :

```csharp
public async Task<(bool Success, string Message)> LoginAsync(string email, string password)
{
    await InitializeAsync();
    var profiles = await _db!.Table<LocalProfile>().ToListAsync();
    var match = profiles.FirstOrDefault(p =>
        string.Equals(p.Email, email, StringComparison.OrdinalIgnoreCase));

    if (match is null)     return (false, "Utilisateur non trouvé.");
    if (match.Password != password) return (false, "Mot de passe incorrect.");
    if (!match.IsActive)   return (false, "Compte désactivé.");

    _currentProfile = match.ToModel();
    return (true, $"✅ Connecté (mode offline) : {match.FullName}");
}
```

### CRUD Machines :

```csharp
public async Task<Machine?> GetMachineByTagReferenceAsync(string tagRef)
{
    await InitializeAsync();
    var local = await _db!.Table<LocalMachine>()
        .Where(m => m.TagReference == tagRef)
        .FirstOrDefaultAsync();
    return local?.ToModel();    // LocalMachine → Machine (modèle ViewModel)
}

public async Task SaveMachineAsync(Machine machine)
{
    await InitializeAsync();
    machine.LastUpdated = DateTime.UtcNow;
    var local = LocalMachine.FromModel(machine);  // Machine → LocalMachine (modèle SQLite)
    if (local.Id == 0)
    {
        await _db!.InsertAsync(local);
        machine.Id = local.Id;   // Récupérer l'ID auto-généré
    }
    else
        await _db!.UpdateAsync(local);
}
```

---

## Étape 6 — `MauiProgram.cs` (Injection de Dépendances)

```csharp
// ── Services ──
// 🎓 Base de Données Locale UNIQUE — pas de switch, pas de Supabase
builder.Services.AddSingleton<IDataService, SqliteDataService>();

// Le service RFID reste IDENTIQUE — DataWedge fonctionne sans réseau
builder.Services.AddSingleton<IRfidService, RfidService>();
builder.Services.AddSingleton<ExcelService>();
```

> 🎓 **Pourquoi `AddSingleton` ?** Parce que `SqliteDataService` ouvre UNE connexion à la base de données et la garde ouverte pendant toute la durée de vie de l'application. Si on utilisait `AddTransient`, chaque page créerait une nouvelle connexion → conflit.

---

## Étape 7 — Verrouillage Scanner (DataWedgeIntentReceiver)

### Le code de verrouillage matériel :

```csharp
public override void OnReceive(Context? context, Intent? intent)
{
    if (intent?.Action != DATAWEDGE_ACTION) return;

    // 🔒 BLOCAGE MATÉRIEL : récupérer l'ID de l'appareil
    string currentScannerId = Microsoft.Maui.Devices.DeviceInfo.Current.Name;
    
    // Si ce n'est PAS le scanner autorisé → ignorer silencieusement
    if (currentScannerId != LeoniRFID.Helpers.Constants.AllowedScannerId)
    {
        System.Diagnostics.Debug.WriteLine(
            $"[SÉCURITÉ] Scan ignoré : l'appareil {currentScannerId} n'est pas autorisé.");
        return;   // ← le scan ne déclenche RIEN
    }

    // Extraire le code EPC du tag RFID
    string? data = intent.GetStringExtra(EXTRA_DATA_STRING);
    // ... (fallback + nettoyage)

    if (!string.IsNullOrEmpty(data))
    {
        data = data.Trim().Replace("\n", "").Replace("\r", "");
        // Envoyer le tag ET l'ID du scanner (Tuple)
        TagReceived?.Invoke(this, (data, currentScannerId));
    }
}
```

### Le flux complet du scan sécurisé :

```
Utilisateur appuie sur la gâchette du Zebra
        │
        ▼
┌──────────────────────────┐
│  DataWedge (Android)     │ → Lit le tag RFID UHF
│  Envoie un Intent        │ → Action: "com.leoni.rfid.SCAN"
└──────────┬───────────────┘
           ▼
┌──────────────────────────────────────────────────┐
│  DataWedgeIntentReceiver.OnReceive()             │
│                                                   │
│  1. DeviceInfo.Current.Name → "MC3300R24346..."   │
│  2. == AllowedScannerId ?                         │
│     ├── ❌ Non → return (scan ignoré)             │
│     └── ✅ Oui → continuer                       │
│  3. Extraire le code EPC du tag                   │
│  4. TagReceived?.Invoke((epc, scannerId))         │
└──────────┬───────────────────────────────────────┘
           ▼
┌──────────────────────────────────────────────────┐
│  RfidService.OnTagReceived()                     │
│  → Propage le tag via TagScanned event           │
└──────────┬───────────────────────────────────────┘
           ▼
┌──────────────────────────────────────────────────┐
│  ScanViewModel.ProcessEpcAsync()                 │
│                                                   │
│  1. Chercher la machine dans SQLite              │
│  2. Créer un ScanEvent avec ScannerId            │
│  3. Afficher les détails de la machine           │
│  4. Proposer les actions (maintenance, etc.)     │
└──────────────────────────────────────────────────┘
```

---

## Étape 8 — Traçabilité matérielle (ScannerId)

Chaque `ScanEvent` enregistre maintenant **quel scanner physique** a fait le scan :

```csharp
// Dans ScanViewModel.ProcessEpcAsync()
var scanEvent = new ScanEvent
{
    TagId = epc,
    MachineId = FoundMachine.Id,
    UserId = _supabase.CurrentProfile?.Id,
    EventType = "Scan",
    Timestamp = DateTime.UtcNow,
    ScannerId = Constants.AllowedScannerId   // ← "MC3300R243465230219"
};
await _supabase.SaveScanEventAsync(scanEvent);
```

> 🎓 **Pourquoi c'est important ?** En usine, si plusieurs terminaux Zebra existent, on peut savoir **exactement lequel** a été utilisé pour chaque action. C'est un critère de traçabilité industrielle.

---

## Étape 9 — Configuration DataWedge (sur le Zebra)

> **⚠️ Configuration critique.** Sans ça, le scan RFID ne fonctionne pas.

| Paramètre | Valeur |
|-----------|--------|
| **Profil** | Créer `LeoniRFID_Profile` |
| **Associated App** | `com.leoni.rfid.production` / `*` |
| **RFID Input** | ✅ Enabled |
| **RFID Hardware Key** | `Gun trigger` |
| **Barcode Input** | ❌ Disabled |
| **Keystroke Output** | ❌ Disabled |
| **Intent Output** | ✅ Enabled |
| **Intent Action** | `com.leoni.rfid.SCAN` |
| **Intent Delivery** | `Broadcast intent` |

### ⚡ DataWedge fonctionne SANS réseau

```
┌──────────────┐     Intent (local)     ┌─────────────────────┐
│ Zebra MC3300x│ ────────────────────→  │ BroadcastReceiver   │
│ RFID Reader  │  com.leoni.rfid.SCAN   │ Vérifie ScannerId   │
│ + DataWedge  │  data_string = EPC     │ → RfidService       │
└──────────────┘                        │ → ScanViewModel     │
                                        │ → SQLite INSERT     │
                                        └─────────────────────┘
```

---

## Étape 10 — Workflow de test complet

```
1.  Installer l'APK sur le Zebra MC3300R243465230219
2.  Configurer DataWedge (voir Étape 9)
3.  Couper le WiFi du Zebra
4.  Lancer l'app → Login : Admin@leoni.com / Admin@1234
5.  Aller sur la page Scan
6.  Appuyer sur la gâchette RFID
7.  DataWedge envoie le code EPC
8.  L'app vérifie l'ID du scanner (MC3300R243465230219 ✅)
9.  L'app cherche le tag dans SQLite local
10. Si trouvé → affiche les détails + boutons d'action
11. Si non trouvé → formulaire pour créer la machine
12. Vérifier la page Dashboard → statistiques depuis SQLite
13. Vérifier la traçabilité → chaque ScanEvent contient le ScannerId
```

---

## 📦 Résumé des fichiers (état actuel)

### Fichiers créés pour le mode offline (8)

| Fichier | Description |
|---------|-------------|
| `Models/Local/LocalMachine.cs` | Modèle SQLite pour machines |
| `Models/Local/LocalScanEvent.cs` | Modèle SQLite pour événements scan (**+ ScannerId**) |
| `Models/Local/LocalMaintenanceSession.cs` | Modèle SQLite pour sessions maintenance |
| `Models/Local/LocalProfile.cs` | Modèle SQLite pour profils (avec Password en clair) |
| `Models/Local/LocalDepartment.cs` | Modèle SQLite pour départements |
| `Services/IDataService.cs` | Interface commune (abstraction) |
| `Services/SqliteDataService.cs` | Implémentation SQLite complète (CRUD + Auth + Seed) |
| `Revision-PFE/Sqlite.md` | Ce document |

### Fichiers modifiés (5)

| Fichier | Modification |
|---------|-------------|
| `LeoniRFID.csproj` | Ajout `sqlite-net-pcl` + `SQLitePCLRaw.bundle_green` |
| `Helpers/Constants.cs` | Ajout `AllowedScannerId`, Supabase marqué comme historique |
| `MauiProgram.cs` | Suppression du switch → directement `SqliteDataService` |
| `Platforms/Android/DataWedgeIntentReceiver.cs` | Vérification `AllowedScannerId` + Tuple `(Tag, ScannerId)` |
| `Services/RfidService.cs` | Handler mis à jour pour le Tuple |
| `Models/ScanEvent.cs` | Ajout du champ `ScannerId` |
| `ViewModels/ScanViewModel.cs` | Ajout `ScannerId = Constants.AllowedScannerId` à chaque ScanEvent |

### Fichiers INCHANGÉS

| Fichier | Pourquoi |
|---------|----------|
| `Services/IRfidService.cs` | L'interface RFID propage juste le tag (string) |
| Tous les `Views/*.xaml` | Les vues ne changent pas (MVVM) |
| `Services/ExcelService.cs` | L'export Excel fonctionne pareil |

---

## ⚠️ Notes importantes — Zebra MC3300x

### 1. Conflit d'applications
Si `123RFID Mobile` ou `RFDemo` tourne en background, ils peuvent **bloquer le lecteur RFID**. Fermer ces apps avant de tester LeoniRFID.

### 2. Chemin de la base SQLite

```
/data/data/com.leoni.rfid.production/files/leoni_rfid_offline.db3
```

Ce chemin est géré automatiquement par `FileSystem.AppDataDirectory` de .NET MAUI. Pas besoin de permissions spéciales.

### 3. Sécurité du mot de passe
En mode offline, les mots de passe sont stockés **en clair** dans SQLite (pas de bcrypt). C'est acceptable pour un PFE/prototype. En production réelle, il faudrait utiliser `SQLCipher` pour chiffrer la base entière.

---

## 🎓 Questions de soutenance sur le mode offline

### Q1 : "Pourquoi SQLite au lieu de Supabase ?"
> En usine, le WiFi peut être instable voire absent dans certaines zones. SQLite permet au Zebra de fonctionner de manière autonome sans aucune dépendance réseau. Les données sont stockées localement sur l'appareil.

### Q2 : "Comment vous avez basculé de Supabase à SQLite sans réécrire les ViewModels ?"
> Grâce à l'interface `IDataService`. Les ViewModels ne connaissent que cette interface. On a simplement changé l'implémentation injectée dans `MauiProgram.cs` : au lieu de `SupabaseService`, on injecte `SqliteDataService`. C'est le principe d'**Inversion de Dépendances** (SOLID).

### Q3 : "Pourquoi verrouiller sur un seul scanner ?"
> Pour la **sécurité industrielle** : seul le terminal autorisé peut interagir avec les données de traçabilité. Si quelqu'un installe l'APK sur un autre appareil Android, les scans seront ignorés silencieusement.

### Q4 : "Comment le scanner est identifié ?"
> Via `Microsoft.Maui.Devices.DeviceInfo.Current.Name`, qui retourne l'identifiant unique du terminal Zebra (ex: `MC3300R243465230219`). Cet ID est comparé à `Constants.AllowedScannerId` dans le `BroadcastReceiver`.

### Q5 : "Les mots de passe sont en clair, c'est pas un problème ?"
> Pour le prototype/PFE, c'est acceptable car la base SQLite est dans le stockage interne de l'app (inaccessible sans root). En production, on utiliserait `SQLCipher` pour chiffrer toute la base de données.
