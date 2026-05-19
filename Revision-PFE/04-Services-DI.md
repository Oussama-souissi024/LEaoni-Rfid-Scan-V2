# 🎓 04 — Services & Injection de Dépendances

## La Couche Service — Le pont entre ViewModel et Base de Données

Les ViewModels ne parlent **JAMAIS** directement à Supabase. Ils passent par les **Services** :

```
ViewModel  →  SupabaseService  →  Supabase (PostgreSQL)
ViewModel  →  IRfidService     →  Matériel Zebra
ViewModel  →  ExcelService     →  Fichiers Excel
```

---

## SupabaseService.cs — Le service principal (extraits clés)

### Initialisation

```csharp
public class SupabaseService
{
    private readonly Supabase.Client _client;
    private Profile? _currentProfile;  // L'utilisateur connecté

    public SupabaseService()
    {
        var options = new Supabase.SupabaseOptions { AutoConnectRealtime = false };
        _client = new Supabase.Client(
            Constants.SupabaseUrl,       // "http://192.168.1.122:8000"
            Constants.SupabaseAnonKey,   // Clé publique
            options
        );
    }

    public async Task InitializeAsync() => await _client.InitializeAsync();

    // ── Helpers de session ──
    public Profile? CurrentProfile => _currentProfile;
    public bool IsAuthenticated => _client.Auth.CurrentUser is not null;
    public bool IsAdmin       => _currentProfile?.Role == Constants.RoleAdmin;
    public bool IsMaintenance => _currentProfile?.Role == Constants.RoleMaintenance;
    public bool IsTechnician  => _currentProfile?.Role == Constants.RoleTechnician;
}
```

### Login

```csharp
public async Task<(bool Success, string Message)> LoginAsync(string email, string password)
{
    try
    {
        // 1. Authentification via Supabase Auth
        var session = await _client.Auth.SignIn(email, password);
        if (session?.User is null)
            return (false, "Identifiants incorrects.");

        // 2. Charger le profil depuis la table "profiles"
        _currentProfile = await GetProfileAsync(session.User.Id);
        if (_currentProfile is null)
            return (false, "User profile not found.");

        // 3. Vérifier que le compte est actif
        if (!_currentProfile.IsActive)
            return (false, "Account disabled. Contact your administrator.");

        return (true, "Login successful!");
    }
    catch (Exception ex)
    {
        return (false, $"Error: {ex.Message}");
    }
}
```

> 🎓 **Pattern Tuple de retour** : `(bool Success, string Message)` permet de retourner 2 valeurs en une seule fois. Le ViewModel peut faire : `var (success, message) = await _supabase.LoginAsync(...)`.

### CRUD Machines

```csharp
// Toutes les machines
public async Task<List<Machine>> GetAllMachinesAsync()
{
    var response = await _client.From<Machine>().Get();
    return response.Models.ToList();
}

// Recherche par tag RFID (pour le scanner)
public async Task<Machine?> GetMachineByTagReferenceAsync(string tagRef)
{
    var response = await _client.From<Machine>()
        .Where(m => m.TagReference == tagRef)
        .Single();
    return response;
}

// Sauvegarder (INSERT ou UPDATE)
public async Task SaveMachineAsync(Machine machine)
{
    machine.LastUpdated = DateTime.UtcNow;
    if (machine.Id == 0)
        await _client.From<Machine>().Insert(machine);  // Nouveau
    else
        await _client.From<Machine>().Update(machine);   // Existant
}
```

### Maintenance Sessions

```csharp
// Démarrer une maintenance
public async Task<MaintenanceSession> StartMaintenanceAsync(int machineId, string? technicianId)
{
    var session = new MaintenanceSession
    {
        MachineId = machineId,
        TechnicianId = technicianId,
        StartedAt = DateTime.UtcNow    // ← Le chrono commence ICI
    };
    var response = await _client.From<MaintenanceSession>().Insert(session);
    return response.Models.First();
}

// Terminer une maintenance
public async Task EndMaintenanceAsync(MaintenanceSession session)
{
    session.EndedAt = DateTime.UtcNow;
    session.DurationMinutes = (session.EndedAt.Value - session.StartedAt).TotalMinutes;
    await _client.From<MaintenanceSession>().Update(session);
}

// Trouver une maintenance en cours (ended_at IS NULL)
public async Task<MaintenanceSession?> GetActiveMaintenanceAsync(int machineId)
{
    var response = await _client.From<MaintenanceSession>()
        .Where(s => s.MachineId == machineId)
        .Filter("ended_at", Postgrest.Constants.Operator.Is, "null")  // WHERE ended_at IS NULL
        .Single();
    return response;
}
```

### Création d'utilisateur (Zero-Knowledge Password)

```csharp
public async Task<(bool Success, string Message)> CreateUserAsync(
    string email, string fullName, string role)
{
    // Mot de passe temporaire que PERSONNE ne connaîtra
    var tempPassword = Guid.NewGuid().ToString("N") + "Ab1!";

    // Appel direct à l'API Admin Supabase (bypass RLS avec ServiceRoleKey)
    using var httpClient = new HttpClient();
    httpClient.DefaultRequestHeaders.Add("apikey", Constants.SupabaseServiceRoleKey);
    httpClient.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", Constants.SupabaseServiceRoleKey);

    var payload = new {
        email, password = tempPassword, email_confirm = true,
        user_metadata = new { full_name = fullName, role }
    };

    var json = JsonSerializer.Serialize(payload);
    var content = new StringContent(json, Encoding.UTF8, "application/json");
    var response = await httpClient.PostAsync(
        $"{Constants.SupabaseUrl}/auth/v1/admin/users", content);

    return response.IsSuccessStatusCode
        ? (true, $"✅ Account created for {email}")
        : (false, "Supabase error");
}
```

---

## IRfidService — Abstraction du matériel RFID

### L'interface (contrat)

```csharp
public interface IRfidService
{
    event EventHandler<string>? TagScanned;  // Événement déclenché quand un tag est lu
    bool IsListening { get; }
    void StartListening();   // Commencer à écouter les scans
    void StopListening();    // Arrêter d'écouter
    void SimulateScan(string epc);  // Pour tester sans matériel
}
```

### L'implémentation

```csharp
public class RfidService : IRfidService
{
    public event EventHandler<string>? TagScanned;
    public bool IsListening { get; private set; }

    public void StartListening()
    {
        IsListening = true;
        // Compilation conditionnelle : ce code existe UNIQUEMENT sur Android
#if ANDROID
        // S'abonner aux scans physiques du Zebra via DataWedge
        LeoniRFID.Platforms.Android.DataWedgeIntentReceiver.TagReceived += OnTagReceived;
#endif
    }

    public void StopListening()
    {
        IsListening = false;
#if ANDROID
        LeoniRFID.Platforms.Android.DataWedgeIntentReceiver.TagReceived -= OnTagReceived;
#endif
    }

    private void OnTagReceived(object? sender, string epc)
    {
        // Normaliser l'EPC et notifier le ViewModel
        TagScanned?.Invoke(this, epc.Trim().ToUpperInvariant());
    }

    public void SimulateScan(string epc)
    {
        if (!string.IsNullOrWhiteSpace(epc))
            TagScanned?.Invoke(this, epc.Trim().ToUpperInvariant());
    }
}
```

### 🎓 Pourquoi une Interface (`IRfidService`) ?

```csharp
// Dans MauiProgram.cs :
builder.Services.AddSingleton<IRfidService, RfidService>();
//                            ↑ Interface   ↑ Implémentation
```

**Avantages** :
1. **Testabilité** : on pourrait créer un `MockRfidService` pour les tests unitaires
2. **Abstraction** : le ViewModel ne sait pas si c'est un vrai Zebra ou un mock
3. **Flexibilité** : on pourrait changer le matériel RFID sans toucher les ViewModels

---

## Injection de Dépendances — Comment ça marche concrètement

```csharp
// 1. Enregistrement dans MauiProgram.cs :
builder.Services.AddSingleton<SupabaseService>();
builder.Services.AddTransient<ScanViewModel>();
builder.Services.AddTransient<ScanPage>();

// 2. Le constructeur de ScanViewModel DEMANDE ses dépendances :
public ScanViewModel(SupabaseService supabase, IRfidService rfid)
{
    _supabase = supabase;  // ← Injecté automatiquement par le container DI
    _rfid = rfid;          // ← Injecté automatiquement par le container DI
}

// 3. Le constructeur de ScanPage DEMANDE son ViewModel :
public ScanPage(ScanViewModel vm)
{
    InitializeComponent();
    BindingContext = vm;   // ← Le ViewModel est injecté automatiquement
}
```

> 🎓 **On ne fait JAMAIS `new ScanViewModel()` !** C'est le container DI qui crée les instances et injecte les dépendances automatiquement. C'est le principe de l'**Inversion of Control (IoC)**.

### Schéma DI complet :

```
Container DI crée ScanPage
    → Il voit que ScanPage a besoin de ScanViewModel
        → Il voit que ScanViewModel a besoin de SupabaseService et IRfidService
            → SupabaseService est Singleton → il réutilise l'instance existante
            → IRfidService est Singleton → il réutilise l'instance existante
        → Il crée ScanViewModel avec les 2 services
    → Il crée ScanPage avec le ScanViewModel
```
