# 🎓 07 — Module Maintenance : Chronomètre Persistant & Sessions

## Architecture du module Maintenance (2 pages)

```
MaintenancePage (Hub)                    MaintenanceSessionPage (Détail)
┌──────────────────────┐                ┌──────────────────────────────┐
│ 🔴 Machines Defect   │   tap sur      │  Machine: Presse Hydro A3   │
│  ├── Presse A3       │ ──────────→    │  Status: 🔧 InMaintenance   │
│  └── Moule B7        │  navigation    │                              │
│                      │  machineId     │  ⏱️ 01:23:45                │
│ 🔧 En Maintenance   │                │                              │
│  └── Injecteur C2    │                │  [Terminer Maintenance]      │
│                      │                │  Notes: "Moteur remplacé"    │
│ 📋 Historique récent │                └──────────────────────────────┘
│  └── Presse D1 (45min│
└──────────────────────┘
```

---

## MaintenanceViewModel.cs — Le Hub

```csharp
public partial class MaintenanceViewModel : BaseViewModel
{
    private readonly SupabaseService _supabase;

    public ObservableCollection<Machine> BrokenMachines { get; } = [];
    public ObservableCollection<Machine> InMaintenanceMachines { get; } = [];
    public ObservableCollection<MaintenanceSession> RecentSessions { get; } = [];

    [ObservableProperty] private int _brokenCount;
    [ObservableProperty] private int _inMaintenanceCount;

    [RelayCommand]
    public async Task LoadAsync()
    {
        var allMachines = await _supabase.GetAllMachinesAsync();

        // Filtrer les machines par statut
        var broken = allMachines.Where(m => m.EquipmentStatus == Constants.StatusBroken);
        var inMaint = allMachines.Where(m => m.EquipmentStatus == Constants.StatusInMaintenance);

        BrokenMachines.Clear();
        foreach (var m in broken) BrokenMachines.Add(m);

        InMaintenanceMachines.Clear();
        foreach (var m in inMaint) InMaintenanceMachines.Add(m);

        // Historique des maintenances terminées
        var history = await _supabase.GetMaintenanceHistoryAsync();
        RecentSessions.Clear();
        foreach (var s in history.Where(s => !s.IsActive).Take(15))
            RecentSessions.Add(s);
    }

    // Navigation vers la page session avec le machineId
    [RelayCommand]
    private async Task SelectMachineAsync(Machine machine)
    {
        await Shell.Current.GoToAsync($"maintenancesession?machineId={machine.Id}");
        //                             ↑ route enregistrée    ↑ paramètre passé
    }
}
```

---

## MaintenanceSessionViewModel.cs — Le Détail avec Chrono

### QueryProperty : recevoir le paramètre de navigation

```csharp
// Quand on navigue vers "maintenancesession?machineId=5"
// .NET MAUI remplit automatiquement MachineId = 5
[QueryProperty(nameof(MachineId), "machineId")]
public partial class MaintenanceSessionViewModel : BaseViewModel
{
    [ObservableProperty] private int _machineId;
    [ObservableProperty] private Machine? _machine;
    [ObservableProperty] private bool   _isMaintenanceActive;
    [ObservableProperty] private string _maintenanceTimer = "00:00:00";
    [ObservableProperty] private bool   _canStartMaintenance;
    private MaintenanceSession? _currentSession;
    private System.Timers.Timer? _timer;
```

### Chargement et détection d'état

```csharp
    [RelayCommand]
    public async Task LoadAsync()
    {
        Machine = (await _supabase.GetAllMachinesAsync())
            .FirstOrDefault(m => m.Id == MachineId);

        if (Machine.EquipmentStatus == Constants.StatusInMaintenance)
        {
            // Machine déjà en maintenance → REPRENDRE le chrono
            _currentSession = await _supabase.GetActiveMaintenanceAsync(Machine.Id);
            if (_currentSession is not null)
            {
                IsMaintenanceActive = true;
                CanStartMaintenance = false;
                StartTimer();  // Le timer reprend depuis started_at en DB
            }
        }
        else if (Machine.EquipmentStatus == Constants.StatusBroken)
        {
            // Machine en panne → peut démarrer la maintenance
            CanStartMaintenance = true;
            IsMaintenanceActive = false;
        }
    }
```

### Commencer la maintenance (avec notes de diagnostic)

```csharp
    [RelayCommand]
    private async Task StartMaintenanceAsync()
    {
        // 1. Demander les notes de diagnostic
        var notes = await Shell.Current.DisplayPromptAsync(
            "🔧 Start Maintenance",
            $"Machine: {Machine.StandardEquipmentName}\n\nDescribe the observed problem:",
            "Start", "Cancel",
            placeholder: "Ex: Blocked motor, abnormal noise...");

        if (notes is null) return;  // Annulé

        // 2. Changer le statut de la machine
        Machine.EquipmentStatus = Constants.StatusInMaintenance;
        await _supabase.SaveMachineAsync(Machine);

        // 3. Créer la session en DB (started_at = NOW)
        _currentSession = await _supabase.StartMaintenanceAsync(
            Machine.Id, _supabase.CurrentProfile?.Id);
        _currentSession.Notes = notes;

        // 4. Traçabilité
        await _supabase.SaveScanEventAsync(new ScanEvent {
            TagId = Machine.TagReference,
            MachineId = Machine.Id,
            UserId = _supabase.CurrentProfile?.Id,
            EventType = Constants.StatusInMaintenance,
            Notes = $"Maintenance started — {notes}",
            Timestamp = DateTime.UtcNow
        });

        // 5. Démarrer le timer visuel
        StartTimer();
        CanStartMaintenance = false;
    }
```

### Terminer la maintenance (avec notes de clôture)

```csharp
    [RelayCommand]
    private async Task EndMaintenanceAsync()
    {
        // 1. Demander les notes de clôture
        var closingNotes = await Shell.Current.DisplayPromptAsync(
            "✅ End Maintenance",
            $"Duration: {MaintenanceTimer}\n\nDescribe the intervention:",
            "End", "Cancel",
            placeholder: "Ex: Belt replacement, recalibration...");

        if (closingNotes is null) return;

        // 2. Stopper le timer
        StopTimer();

        // 3. Clôturer la session en DB (ended_at = NOW, calcul durée)
        _currentSession.Notes = $"{_currentSession.Notes} | Closing: {closingNotes}";
        await _supabase.EndMaintenanceAsync(_currentSession);
        // → ended_at = DateTime.UtcNow
        // → duration_minutes = (ended_at - started_at).TotalMinutes

        // 4. Remettre la machine en Active
        Machine.EquipmentStatus = Constants.StatusActive;
        await _supabase.SaveMachineAsync(Machine);

        // 5. Retour au hub
        await Shell.Current.GoToAsync("..");
    }
```

---

## Le Chronomètre Persistant — Comment ça marche

### Principe clé : le timer ne compte PAS localement

```
❌ MAUVAIS : var start = DateTime.Now; → Perdu si l'app est fermée
✅ BON : started_at stocké en DB → Timer = DateTime.UtcNow - started_at
```

### Le code du timer

```csharp
    private void StartTimer()
    {
        IsMaintenanceActive = true;
        _timer = new System.Timers.Timer(1000);  // Tick chaque seconde
        _timer.Elapsed += (s, e) => UpdateTimerDisplay();
        _timer.Start();
        UpdateTimerDisplay();
    }

    private void UpdateTimerDisplay()
    {
        if (_currentSession is null) return;

        // Calculer le temps écoulé depuis started_at (en DB)
        var startUtc = _currentSession.StartedAt.ToUniversalTime();
        var elapsed = DateTime.UtcNow - startUtc;

        // MainThread obligatoire car le Timer tourne sur un thread secondaire
        MainThread.BeginInvokeOnMainThread(() =>
        {
            MaintenanceTimer = elapsed.ToString(@"hh\:mm\:ss");
        });
    }

    private void StopTimer()
    {
        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;
        IsMaintenanceActive = false;
    }
```

### 🎓 Pourquoi `MainThread.BeginInvokeOnMainThread` ?

```
System.Timers.Timer → tourne sur un thread SECONDAIRE (background)
XAML UI             → ne peut être modifié que depuis le thread PRINCIPAL

Sans MainThread : CRASH → "Cannot access UI from background thread"
Avec MainThread : OK → la mise à jour est transférée au thread principal
```

### 🎓 Pourquoi le timer est "persistant" ?

```
Scénario : L'agent commence une maintenance à 10h00
           → started_at = 10:00:00 enregistré en DB
           L'agent ferme l'app à 10h30
           L'agent rouvre l'app à 11h00

Timer classique : afficherait 00:00:00 (perdu)
Timer persistant : affiche 01:00:00 (calculé depuis started_at en DB)
```

Le timer **ne stocke rien localement**. À chaque tick, il recalcule :
```
elapsed = DateTime.UtcNow - _currentSession.StartedAt
```
