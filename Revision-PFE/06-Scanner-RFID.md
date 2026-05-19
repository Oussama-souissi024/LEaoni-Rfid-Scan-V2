# 🎓 06 — Scanner RFID & Intégration Zebra DataWedge

## Comment le Zebra MC3300x communique avec l'app

```
┌──────────────────┐     Intent Android      ┌─────────────────────┐
│  Zebra MC3300x   │ ──────────────────────→ │  BroadcastReceiver  │
│  Module RFID     │   com.symbol.datawedge  │  (Android natif)    │
│  + DataWedge     │   data_string = EPC     │  DataWedgeIntent... │
└──────────────────┘                         └─────────┬───────────┘
                                                       │ Event C#
                                              ┌────────▼──────────┐
                                              │   RfidService     │
                                              │   TagScanned      │
                                              └────────┬──────────┘
                                                       │ Event
                                              ┌────────▼──────────┐
                                              │   ScanViewModel   │
                                              │   ProcessEpcAsync │
                                              └───────────────────┘
```

### DataWedge = application préinstallée sur tous les Zebra
- Elle gère le matériel RFID/Barcode
- On la configure pour envoyer un **Intent Android** quand un tag est scanné
- Notre app reçoit cet intent via un **BroadcastReceiver**

---

## Le BroadcastReceiver Android natif

Fichier : `Platforms/Android/DataWedgeIntentReceiver.cs`

```csharp
using Android.Content;

namespace LeoniRFID.Platforms.Android;

// BroadcastReceiver = composant Android qui écoute les "broadcasts" système
[BroadcastReceiver(Exported = false)]
[IntentFilter(new[] { "com.symbol.datawedge.api.RESULT_ACTION" })]
public class DataWedgeIntentReceiver : BroadcastReceiver
{
    // Événement statique : permet à RfidService de s'y abonner
    public static event EventHandler<string>? TagReceived;

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (intent?.Action == null) return;

        // Extraire le code EPC du tag RFID depuis l'intent
        var epcData = intent.GetStringExtra("com.symbol.datawedge.data_string");

        if (!string.IsNullOrEmpty(epcData))
        {
            TagReceived?.Invoke(this, epcData);
        }
    }
}
```

> 🎓 **Compilation conditionnelle** : Ce fichier est dans `Platforms/Android/` → il n'existe QUE pour Android. Sur Windows, il est ignoré.

---

## ScanViewModel.cs — Le cœur métier

### Initialisation et abonnement

```csharp
public partial class ScanViewModel : BaseViewModel
{
    private readonly IRfidService    _rfid;
    private readonly SupabaseService _supabase;

    public ScanViewModel(SupabaseService supabase, IRfidService rfid)
    {
        _supabase = supabase;
        _rfid = rfid;
        Title = "RFID Scanner";

        // S'abonner à l'événement TagScanned du service RFID
        _rfid.TagScanned += OnTagScanned;
    }
```

### Démarrer/Arrêter le scan

```csharp
    [RelayCommand]
    private void StartScan()
    {
        IsScanning = true;
        FoundMachine = null;
        ScanStatusText = "Reading...";
        _rfid.StartListening();  // → Active le BroadcastReceiver
    }

    [RelayCommand]
    private void StopScan()
    {
        IsScanning = false;
        _rfid.StopListening();   // → Désactive le BroadcastReceiver
    }
```

### Callback du scan matériel

```csharp
    // Appelé automatiquement quand le Zebra lit un tag
    private async void OnTagScanned(object? sender, string epc)
    {
        _rfid.StopListening();  // Un seul scan à la fois
        IsScanning = false;
        await ProcessEpcAsync(epc);  // Traiter le code EPC
    }
```

### Traitement de l'EPC scanné (logique métier principale)

```csharp
    private async Task ProcessEpcAsync(string epc)
    {
        IsBusy = true;
        ScannedEpc = epc;

        try
        {
            // 1. Déterminer le rôle de l'utilisateur connecté
            IsTechnician       = _supabase.IsTechnician;
            IsMaintenanceAgent = _supabase.IsMaintenance;

            // 2. Chercher la machine par tag_reference dans Supabase
            FoundMachine = await _supabase.GetMachineByTagReferenceAsync(epc);
            TagNotFound  = FoundMachine is null;

            if (TagNotFound)
            {
                // Tag inconnu → proposer d'enregistrer une nouvelle machine
                ScanStatusText = "🆕 Unknown tag — Register as a new machine?";
                ShowRegisterForm = true;
            }
            else
            {
                ScanStatusText = $"✅ Machine found: {FoundMachine!.StandardEquipmentName}";

                // 3. Traçabilité : enregistrer le scan
                await _supabase.SaveScanEventAsync(new ScanEvent {
                    TagId = epc,
                    MachineId = FoundMachine.Id,
                    UserId = _supabase.CurrentProfile?.Id,
                    EventType = "Scan",
                    Timestamp = DateTime.UtcNow
                });

                // 4. Si maintenance en cours → reprendre le timer
                if (FoundMachine.EquipmentStatus == Constants.StatusInMaintenance)
                    await ResumeTimerFromDbAsync();

                // 5. Auto-prompt maintenance
                if (IsMaintenanceAgent && FoundMachine.EquipmentStatus == Constants.StatusDefect)
                {
                    bool start = await Shell.Current.DisplayAlert(
                        "🔧 Defective machine detected",
                        $"{FoundMachine.Name}\nStart maintenance?",
                        "Yes", "No");
                    if (start) await Shell.Current.GoToAsync("//maintenance");
                }
            }

            // 6. Mettre à jour les boutons visibles selon rôle + statut
            UpdateButtonVisibility();
        }
        finally { IsBusy = false; }
    }
```

### Visibilité des boutons par rôle

```csharp
    private void UpdateButtonVisibility()
    {
        var status = FoundMachine?.EquipmentStatus;

        // Technicien : peut signaler une panne SI machine Active
        CanReportBroken = IsTechnician && status == Constants.StatusRunning;

        // Agent Maintenance : peut commencer SI machine Defect
        CanStartMaintenance = IsMaintenanceAgent && status == Constants.StatusBroken;

        // Agent Maintenance : peut terminer SI machine InMaintenance
        CanEndMaintenance = IsMaintenanceAgent && status == Constants.StatusInMaintenance;
    }
```

### Actions par rôle

```csharp
    // TECHNICIEN : Signaler une panne (Active → Defect)
    [RelayCommand]
    private async Task ReportBrokenAsync()
    {
        FoundMachine.EquipmentStatus = Constants.StatusBroken;
        await _supabase.SaveMachineAsync(FoundMachine);

        // Traçabilité
        await _supabase.SaveScanEventAsync(new ScanEvent {
            TagId = FoundMachine.TagReference,
            MachineId = FoundMachine.Id,
            UserId = _supabase.CurrentProfile?.Id,
            EventType = Constants.StatusBroken,
            Notes = "Machine reported as defective by technician",
            Timestamp = DateTime.UtcNow
        });
    }
```

### Enregistrer une nouvelle machine (tag inconnu)

```csharp
    [RelayCommand]
    private async Task RegisterMachineAsync()
    {
        var newMachine = new Machine
        {
            TagReference = ScannedEpc,
            StandardEquipmentName = NewMachineName.Trim(),
            Plant = SelectedPlant ?? "LTN1",
            EquipmentStatus = Constants.StatusPassive,  // Nouvelle → Passive
            YearOfConstruction = DateTime.Now.Year
        };
        await _supabase.SaveMachineAsync(newMachine);

        // Recharger pour obtenir l'ID auto-généré
        FoundMachine = await _supabase.GetMachineByTagReferenceAsync(ScannedEpc);
    }
```

### Libération des ressources

```csharp
    public void OnDisappearing()
    {
        _rfid.StopListening();  // Libérer le matériel
        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;
    }
}
```

> 🎓 **Question soutenance** : "Pourquoi libérer le matériel dans OnDisappearing ?"
> **Réponse** : Le module RFID est une ressource matérielle partagée. Si on ne le libère pas quand on quitte la page, il reste bloqué et les autres apps ne peuvent pas l'utiliser. C'est le même principe que fermer un fichier après lecture.
