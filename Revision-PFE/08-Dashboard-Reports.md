# 🎓 08 — Dashboard, Rapports & Export Excel

## DashboardViewModel.cs — Statistiques temps réel

```csharp
public partial class DashboardViewModel : BaseViewModel
{
    // ── Informations utilisateur ──
    [ObservableProperty] private string _userName = string.Empty;
    [ObservableProperty] private string _userRole = string.Empty;
    [ObservableProperty] private string _userInitials = string.Empty;

    // ── Compteurs par statut ──
    [ObservableProperty] private int _totalMachines;
    [ObservableProperty] private int _activeCount;
    [ObservableProperty] private int _defectCount;
    [ObservableProperty] private int _inMaintenanceCount;
    [ObservableProperty] private int _passiveCount;
    [ObservableProperty] private int _scrappedCount;
    [ObservableProperty] private int _transferCount;

    public ObservableCollection<ScanEvent> RecentEvents { get; } = [];

    [RelayCommand]
    public async Task LoadDashboard()
    {
        // Utilisateur connecté
        UserName = _supabase.CurrentProfile?.FullName ?? "User";
        UserRole = _supabase.CurrentProfile?.RoleDisplay ?? "Unknown";
        UserInitials = _supabase.CurrentProfile?.Initials ?? "?";

        // Statistiques
        var machines = await _supabase.GetAllMachinesAsync();
        TotalMachines      = machines.Count;
        ActiveCount        = machines.Count(m => m.EquipmentStatus == "Active");
        DefectCount        = machines.Count(m => m.EquipmentStatus == "Defect");
        InMaintenanceCount = machines.Count(m => m.EquipmentStatus == "InMaintenance");
        PassiveCount       = machines.Count(m => m.EquipmentStatus == "Passive");
        ScrappedCount      = machines.Count(m => m.EquipmentStatus == "Scrapped");
        TransferCount      = machines.Count(m => m.EquipmentStatus.StartsWith("Transfer"));

        // 10 derniers événements
        var events = await _supabase.GetRecentEventsAsync(10);
        RecentEvents.Clear();
        foreach (var e in events) RecentEvents.Add(e);
    }
}
```

> 🎓 **LINQ** : `machines.Count(m => m.EquipmentStatus == "Active")` est une expression **lambda** qui filtre et compte en une seule ligne.

---

## ReportViewModel.cs — Rapports filtrés

```csharp
public partial class ReportViewModel : BaseViewModel
{
    // ── Filtres ──
    [ObservableProperty] private string _selectedDepartment = "All";
    [ObservableProperty] private string _selectedStatus = "All";
    [ObservableProperty] private DateTime _startDate = DateTime.Now.AddMonths(-1);
    [ObservableProperty] private DateTime _endDate = DateTime.Now;

    // ── Résultats ──
    public ObservableCollection<Machine> FilteredMachines { get; } = [];
    public ObservableCollection<MaintenanceSession> FilteredSessions { get; } = [];

    // ── Statistiques maintenance ──
    [ObservableProperty] private int    _totalInterventions;
    [ObservableProperty] private double _avgDuration;
    [ObservableProperty] private double _totalDuration;

    [RelayCommand]
    private async Task LoadReportAsync()
    {
        var machines = await _supabase.GetAllMachinesAsync();
        var sessions = await _supabase.GetMaintenanceHistoryAsync();

        // Appliquer les filtres
        var filtered = machines.AsEnumerable();
        if (SelectedDepartment != "All")
            filtered = filtered.Where(m => m.Plant == SelectedDepartment);
        if (SelectedStatus != "All")
            filtered = filtered.Where(m => m.EquipmentStatus == SelectedStatus);

        FilteredMachines.Clear();
        foreach (var m in filtered) FilteredMachines.Add(m);

        // Statistiques maintenance
        var completedSessions = sessions
            .Where(s => !s.IsActive && s.DurationMinutes.HasValue)
            .Where(s => s.StartedAt >= StartDate && s.StartedAt <= EndDate);

        TotalInterventions = completedSessions.Count();
        AvgDuration = completedSessions.Any()
            ? completedSessions.Average(s => s.DurationMinutes!.Value) : 0;
        TotalDuration = completedSessions.Sum(s => s.DurationMinutes!.Value);
    }
```

### Export Excel

```csharp
    [RelayCommand]
    private async Task ExportExcelAsync()
    {
        var excelService = new ExcelService();
        var machines = FilteredMachines.ToList();
        var events = await _supabase.GetRecentEventsAsync(100);

        // Génère le fichier Excel
        string filePath = await excelService.ExportMachinesAsync(machines, events.ToList());

        // Partager via l'API Share native d'Android
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "LEONI RFID Report",
            File = new ShareFile(filePath)
        });
    }
}
```

---

## ExcelService.cs — Export avec ClosedXML

```csharp
public class ExcelService
{
    public async Task<string> ExportMachinesAsync(
        List<Machine> machines, List<ScanEvent> events)
    {
        using var workbook = new XLWorkbook();

        // ══════ ONGLET 1 : Machines ══════
        var ws1 = workbook.Worksheets.Add("Machines");

        // En-têtes
        ws1.Cell(1, 1).Value = "Tag Reference";
        ws1.Cell(1, 2).Value = "Equipment Name";
        ws1.Cell(1, 3).Value = "Plant";
        ws1.Cell(1, 4).Value = "Serial Number";
        ws1.Cell(1, 5).Value = "Status";
        ws1.Cell(1, 6).Value = "Year";

        // Style des en-têtes
        var headerRange = ws1.Range(1, 1, 1, 6);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.DarkBlue;
        headerRange.Style.Font.FontColor = XLColor.White;

        // Données avec coloration par statut
        for (int i = 0; i < machines.Count; i++)
        {
            var m = machines[i];
            int row = i + 2;
            ws1.Cell(row, 1).Value = m.TagReference;
            ws1.Cell(row, 2).Value = m.StandardEquipmentName;
            ws1.Cell(row, 3).Value = m.Plant;
            ws1.Cell(row, 4).Value = m.SerialNumber;
            ws1.Cell(row, 5).Value = m.EquipmentStatus;
            ws1.Cell(row, 6).Value = m.YearOfConstruction;

            // Coloration automatique selon le statut
            var statusCell = ws1.Cell(row, 5);
            statusCell.Style.Fill.BackgroundColor = m.EquipmentStatus switch
            {
                "Active"        => XLColor.LightGreen,
                "Defect"        => XLColor.LightCoral,
                "InMaintenance" => XLColor.LightYellow,
                "Passive"       => XLColor.LightGray,
                "Scrapped"      => XLColor.DarkGray,
                _               => XLColor.White
            };
        }

        ws1.Columns().AdjustToContents();  // Auto-ajuster les largeurs

        // ══════ ONGLET 2 : Événements RFID ══════
        var ws2 = workbook.Worksheets.Add("RFID Events");
        // ... même logique pour les événements ...

        // Sauvegarder le fichier
        var fileName = $"LEONI_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        var filePath = Path.Combine(FileSystem.CacheDirectory, fileName);
        workbook.SaveAs(filePath);

        return filePath;
    }
}
```

> 🎓 **ClosedXML** : bibliothèque C# qui permet de créer des fichiers Excel (.xlsx) sans avoir Microsoft Office installé. Elle utilise le format Open XML.

### 🎓 Pattern Switch Expression pour la coloration :

```csharp
m.EquipmentStatus switch
{
    "Active"        => XLColor.LightGreen,   // Vert
    "Defect"        => XLColor.LightCoral,   // Rouge
    "InMaintenance" => XLColor.LightYellow,  // Jaune
    _               => XLColor.White         // Défaut
};
```

C'est une **switch expression** C# 8+ — plus concise que le switch/case classique.
