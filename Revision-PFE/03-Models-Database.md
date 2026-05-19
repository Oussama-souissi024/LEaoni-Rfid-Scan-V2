# 🎓 03 — Models & Mapping ORM Supabase

## Comment C# communique avec PostgreSQL

Supabase utilise **Postgrest** (API REST auto-générée depuis le schéma PostgreSQL). Le client C# `supabase-csharp` mappe automatiquement les classes C# vers les tables SQL grâce aux **attributs** :

```
Classe C# + Attributs  →  Postgrest  →  Table PostgreSQL
     Machine.cs        →   API REST  →   table "machines"
```

---

## Machine.cs — Le modèle principal

```csharp
using Newtonsoft.Json;
using Postgrest.Attributes;
using Postgrest.Models;

namespace LeoniRFID.Models;

[Table("machines")]  // ← Mappe cette classe vers la table "machines" dans PostgreSQL
public class Machine : BaseModel  // BaseModel = classe de base Postgrest
{
    // ── Colonnes DB (mappées automatiquement) ─────────────────────────
    [PrimaryKey("id", false)]  // false = auto-incrémenté par PostgreSQL
    public int Id { get; set; }

    [Column("tag_reference")]  // ← Nom de la colonne dans PostgreSQL
    public string TagReference { get; set; } = string.Empty;

    [Column("standard_equipment_name")]
    public string StandardEquipmentName { get; set; } = string.Empty;

    [Column("plant")]
    public string Plant { get; set; } = string.Empty;

    [Column("area")]
    public string Area { get; set; } = string.Empty;

    [Column("serial_number")]
    public string SerialNumber { get; set; } = string.Empty;

    [Column("immobilisation_number")]
    public string ImmobilisationNumber { get; set; } = string.Empty;

    [Column("cao_number")]
    public string? CaoNumber { get; set; }  // Nullable (string?)

    [Column("year_of_construction")]
    public int YearOfConstruction { get; set; }

    [Column("equipment_status")]
    public string EquipmentStatus { get; set; } = "Active";

    [Column("notes")]
    public string? Notes { get; set; }

    [Column("last_updated")]
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;

    // ── Propriétés CALCULÉES (pas envoyées à la DB) ──────────────────
    // [JsonIgnore] = Newtonsoft.Json ignore cette propriété lors de la sérialisation
    // → Supabase ne tentera PAS de l'insérer comme colonne DB

    [JsonIgnore]
    public int Age => DateTime.Now.Year - YearOfConstruction;

    [JsonIgnore]
    public string StatusDisplay => EquipmentStatus switch
    {
        "Active"            => "✅ Active",
        "Passive"           => "⏸️ Passive",
        "Defect"            => "🔴 Defect",
        "InMaintenance"     => "🔧 Maintenance en cours",
        "Scrapped"          => "❌ Scrapped",
        "TransferDone"      => "🔄 Transfer Done",
        "TransferOngoing"   => "🔃 Transfer Ongoing",
        "TransferAvailable" => "📦 Transfer Available",
        _                   => EquipmentStatus
    };

    // Aliases de compatibilité pour les anciens ViewModels
    [JsonIgnore] public string Name => StandardEquipmentName;
    [JsonIgnore] public string Department => Plant;
    [JsonIgnore] public string TagId => TagReference;
    [JsonIgnore]
    public string Status { get => EquipmentStatus; set => EquipmentStatus = value; }
}
```

### 🎓 Points clés à retenir :

1. **`[Table("machines")]`** → Lie la classe à la table SQL
2. **`[Column("tag_reference")]`** → Lie la propriété à la colonne SQL
3. **`[PrimaryKey("id", false)]`** → `false` = l'ID est auto-incrémenté par la DB
4. **`[JsonIgnore]`** → Propriété calculée, PAS une colonne DB
5. **`string?`** → Nullable : la colonne peut contenir NULL en DB

---

## Profile.cs — Utilisateur

```csharp
[Table("profiles")]
public class Profile : BaseModel
{
    [PrimaryKey("id", false)]
    public string Id { get; set; } = string.Empty;  // UUID (pas int)

    [Column("full_name")]
    public string FullName { get; set; } = string.Empty;

    [Column("role")]
    public string Role { get; set; } = "Technician";

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("must_change_password")]
    public bool MustChangePassword { get; set; } = true;

    // Propriétés calculées
    [JsonIgnore] public bool IsAdmin => Role == "Admin";
    [JsonIgnore] public bool IsMaintenance => Role == "Maintenance";

    [JsonIgnore]
    public string RoleDisplay => Role switch
    {
        "Admin"       => "👑 Administrateur",
        "Maintenance" => "🔧 Agent Maintenance",
        _             => "👷 Technicien"
    };

    [JsonIgnore]
    public string Initials =>
        string.Join("", FullName.Split(' ')
            .Where(w => w.Length > 0)
            .Take(2)
            .Select(w => char.ToUpper(w[0]))).PadRight(2);
    // "Ahmed Ali" → "AA", "Oussama" → "O "
}
```

---

## MaintenanceSession.cs — Session de maintenance avec chronomètre

```csharp
[Table("maintenance_sessions")]
public class MaintenanceSession : BaseModel
{
    [PrimaryKey("id", false)]
    public int Id { get; set; }

    [Column("machine_id")]
    public int MachineId { get; set; }

    [Column("technician_id")]
    public string? TechnicianId { get; set; }

    [Column("started_at")]
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    [Column("ended_at")]
    public DateTime? EndedAt { get; set; }  // NULL = maintenance en cours

    [Column("duration_minutes")]
    public double? DurationMinutes { get; set; }

    [Column("notes")]
    public string? Notes { get; set; }

    // Propriétés calculées
    [JsonIgnore]
    public string DurationDisplay => DurationMinutes.HasValue
        ? TimeSpan.FromMinutes(DurationMinutes.Value).ToString(@"hh\hmm\min")
        : "⏱️ En cours…";

    [JsonIgnore]
    public bool IsActive => EndedAt is null;  // Pas encore terminé
}
```

### 🎓 Le pattern Nullable pour "en cours" :

```
ended_at = NULL  →  Maintenance EN COURS  →  IsActive = true
ended_at = date  →  Maintenance TERMINÉE  →  IsActive = false
```

C'est un pattern courant en DB : on utilise `NULL` pour indiquer qu'une action n'est pas encore terminée.

---

## ScanEvent.cs — Traçabilité

```csharp
[Table("scan_events")]
public class ScanEvent : BaseModel
{
    [PrimaryKey("id", false)]
    public int Id { get; set; }

    [Column("tag_id")]
    public string TagId { get; set; } = string.Empty;

    [Column("machine_id")]
    public int MachineId { get; set; }

    [Column("user_id")]
    public string? UserId { get; set; }

    [Column("event_type")]
    public string EventType { get; set; } = "Scan";
    // Types : "Scan", "Registered", "Defect", "InMaintenance", "Active"

    [Column("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [Column("notes")]
    public string? Notes { get; set; }
}
```

---

## Comment utiliser les Models avec Supabase

### SELECT (Lire)
```csharp
// Toutes les machines
var response = await _client.From<Machine>().Get();
List<Machine> machines = response.Models.ToList();

// Filtrer par statut
var broken = await _client.From<Machine>()
    .Where(m => m.EquipmentStatus == "Defect")
    .Get();

// Chercher par tag RFID
var machine = await _client.From<Machine>()
    .Where(m => m.TagReference == "E200001722...")
    .Single();  // Retourne 1 ou null
```

### INSERT (Créer)
```csharp
var newMachine = new Machine
{
    TagReference = "E200001722...",
    StandardEquipmentName = "Presse A3",
    Plant = "LTN1",
    EquipmentStatus = "Active"
};
await _client.From<Machine>().Insert(newMachine);
```

### UPDATE (Modifier)
```csharp
machine.EquipmentStatus = "Defect";
machine.LastUpdated = DateTime.UtcNow;
await _client.From<Machine>().Update(machine);
```

### DELETE (Supprimer)
```csharp
await _client.From<Machine>()
    .Where(m => m.Id == machine.Id)
    .Delete();
```

### ORDER + LIMIT
```csharp
var recentEvents = await _client.From<ScanEvent>()
    .Order("timestamp", Postgrest.Constants.Ordering.Descending)
    .Limit(10)
    .Get();
```
