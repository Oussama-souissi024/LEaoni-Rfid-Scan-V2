# 🎓 09 — RBAC & Navigation Shell

## AppShell : Le système de navigation

`AppShell.xaml` définit le **menu latéral** (Flyout) et toutes les routes de l'application :

```xml
<Shell xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
       x:Class="LeoniRFID.AppShell">

    <!-- Page Login (pas dans le menu latéral) -->
    <ShellContent Route="login" ContentTemplate="{DataTemplate views:LoginPage}"
                  FlyoutItemIsVisible="False" />

    <!-- Pages accessibles à TOUS -->
    <FlyoutItem Title="📊 Dashboard" Route="dashboard">
        <ShellContent ContentTemplate="{DataTemplate views:DashboardPage}" />
    </FlyoutItem>

    <FlyoutItem Title="📡 Scanner" Route="scan">
        <ShellContent ContentTemplate="{DataTemplate views:ScanPage}" />
    </FlyoutItem>

    <FlyoutItem Title="🏭 Machines" Route="machinelist">
        <ShellContent ContentTemplate="{DataTemplate views:MachineListPage}" />
    </FlyoutItem>

    <FlyoutItem Title="📋 Reports" Route="report">
        <ShellContent ContentTemplate="{DataTemplate views:ReportPage}" />
    </FlyoutItem>

    <!-- 🔧 MAINTENANCE : visible seulement pour Maintenance + Admin -->
    <FlyoutItem Title="🔧 Maintenance" Route="maintenance"
                x:Name="MaintenanceFlyoutItem">
        <ShellContent ContentTemplate="{DataTemplate views:MaintenancePage}" />
    </FlyoutItem>

    <!-- 👑 ADMIN : visible seulement pour Admin -->
    <FlyoutItem Title="⚙️ Admin" Route="admin"
                x:Name="AdminFlyoutItem">
        <ShellContent ContentTemplate="{DataTemplate views:AdminPage}" />
    </FlyoutItem>

    <FlyoutItem Title="👤 Users" Route="usermanagement"
                x:Name="UserMgmtFlyoutItem">
        <ShellContent ContentTemplate="{DataTemplate views:UserManagementPage}" />
    </FlyoutItem>

    <FlyoutItem Title="🏭 Departments" Route="departments"
                x:Name="DepartmentFlyoutItem">
        <ShellContent ContentTemplate="{DataTemplate views:DepartmentPage}" />
    </FlyoutItem>
</Shell>
```

### Routes enregistrées dynamiquement (pour la navigation imbriquée) :

```csharp
// Dans le constructeur AppShell :
Routing.RegisterRoute("machinedetail", typeof(MachineDetailPage));
Routing.RegisterRoute("maintenancesession", typeof(MaintenanceSessionPage));
```

> 🎓 Ces routes ne sont PAS dans le menu latéral. On y navigue **programmatiquement** :
> ```csharp
> await Shell.Current.GoToAsync($"machinedetail?machineId={machine.Id}");
> await Shell.Current.GoToAsync($"maintenancesession?machineId={machine.Id}");
> ```

---

## RBAC Dynamique — `UpdateAdminVisibility()`

Le code-behind `AppShell.xaml.cs` contrôle **dynamiquement** quels menus sont visibles :

```csharp
public partial class AppShell : Shell
{
    private readonly IServiceProvider _services;

    public AppShell(IServiceProvider services)
    {
        _services = services;
        InitializeComponent();

        // Routes pour les pages non-menu
        Routing.RegisterRoute("machinedetail", typeof(MachineDetailPage));
        Routing.RegisterRoute("maintenancesession", typeof(MaintenanceSessionPage));
    }

    // Appelé à CHAQUE navigation
    protected override void OnNavigated(ShellNavigatedEventArgs args)
    {
        base.OnNavigated(args);
        UpdateAdminVisibility();  // ← Recalcule les permissions
    }

    private void UpdateAdminVisibility()
    {
        var supabase = _services.GetService<SupabaseService>();
        bool isAdmin = supabase?.IsAdmin ?? false;
        bool isMaintenance = supabase?.IsMaintenance ?? false;

        // 🔧 Maintenance : visible pour Maintenance ET Admin
        if (MaintenanceFlyoutItem != null)
        {
            bool show = isMaintenance || isAdmin;
            MaintenanceFlyoutItem.FlyoutItemIsVisible = show;
            MaintenanceFlyoutItem.IsVisible = show;
        }

        // 👑 Admin, Users, Departments : visible UNIQUEMENT pour Admin
        if (AdminFlyoutItem != null)
        {
            AdminFlyoutItem.FlyoutItemIsVisible = isAdmin;
            AdminFlyoutItem.IsVisible = isAdmin;
        }

        if (UserMgmtFlyoutItem != null)
        {
            UserMgmtFlyoutItem.FlyoutItemIsVisible = isAdmin;
            UserMgmtFlyoutItem.IsVisible = isAdmin;
        }

        if (DepartmentFlyoutItem != null)
        {
            DepartmentFlyoutItem.FlyoutItemIsVisible = isAdmin;
            DepartmentFlyoutItem.IsVisible = isAdmin;
        }
    }
}
```

### Tableau de visibilité :

| Menu | Technician | Maintenance | Admin |
|------|:---:|:---:|:---:|
| Dashboard | ✅ | ✅ | ✅ |
| Scanner | ✅ | ✅ | ✅ |
| Machines | ✅ | ✅ | ✅ |
| Reports | ✅ | ✅ | ✅ |
| **Maintenance** | ❌ | ✅ | ✅ |
| **Admin** | ❌ | ❌ | ✅ |
| **Users** | ❌ | ❌ | ✅ |
| **Departments** | ❌ | ❌ | ✅ |

---

## Sécurité Double Couche

### Couche 1 : Front-End (RBAC dans AppShell)

```
Technician se connecte → UpdateAdminVisibility()
→ MaintenanceFlyoutItem.IsVisible = false → Menu invisible
→ L'utilisateur NE VOIT PAS le menu Maintenance
```

### Couche 2 : Back-End (Row Level Security dans PostgreSQL)

```sql
-- Même si quelqu'un modifie l'app pour afficher le menu,
-- PostgreSQL bloque l'accès aux données
CREATE POLICY "profiles_select" ON profiles
    FOR SELECT USING (auth.uid() = id OR role = 'Admin');

CREATE POLICY "machines_update" ON machines
    FOR UPDATE USING (
        EXISTS (
            SELECT 1 FROM profiles
            WHERE id = auth.uid()
            AND role IN ('Admin', 'Maintenance')
        )
    );
```

> 🎓 **Question soutenance** : "Pourquoi deux couches de sécurité ?"
> **Réponse** : La sécurité front-end (masquer les menus) est une **commodité UX** — elle simplifie l'interface. Mais elle est contournable. La vraie sécurité est **côté serveur** avec RLS. Même si un développeur malveillant modifie l'APK, PostgreSQL refusera les requêtes non autorisées.

---

## Types de Navigation

### 1. Navigation Absolue (`//`)
```csharp
await Shell.Current.GoToAsync("//dashboard");
// → Va directement à la page Dashboard (efface la pile de navigation)
```

### 2. Navigation Relative (push)
```csharp
await Shell.Current.GoToAsync($"machinedetail?machineId={id}");
// → Empile MachineDetailPage au-dessus de la page actuelle
```

### 3. Navigation Retour
```csharp
await Shell.Current.GoToAsync("..");
// → Retour à la page précédente (dépile)
```

### 4. Passage de paramètres
```csharp
// Envoi :
await Shell.Current.GoToAsync($"maintenancesession?machineId={machine.Id}");

// Réception (dans le ViewModel) :
[QueryProperty(nameof(MachineId), "machineId")]
public partial class MaintenanceSessionViewModel : BaseViewModel
{
    [ObservableProperty] private int _machineId;
    // MachineId sera automatiquement = machine.Id
}
```

---

## Déconnexion

```csharp
private async void OnLogoutClicked(object sender, EventArgs e)
{
    var supabase = _services.GetService<SupabaseService>();
    if (supabase is not null) await supabase.LogoutAsync();
    FlyoutIsPresented = false;              // Ferme le menu latéral
    await GoToAsync("//login");              // Retour au login
}
```
