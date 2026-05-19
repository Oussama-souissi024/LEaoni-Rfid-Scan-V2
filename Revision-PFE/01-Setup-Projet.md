# 🎓 01 — Setup du Projet & Configuration

## Étape 1 : Création du projet .NET MAUI

```bash
# Dans Visual Studio 2022 :
# Fichier → Nouveau → Projet → ".NET MAUI App"
# Nom : LeoniRFID
# Framework : .NET 9.0
```

Le fichier `LeoniRFID.csproj` est le cœur de la configuration :

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <!-- Cible UNIQUEMENT Android (pas iOS, pas Windows) -->
    <TargetFrameworks>net9.0-android</TargetFrameworks>
    <OutputType>Exe</OutputType>
    <RootNamespace>LeoniRFID</RootNamespace>
    <UseMaui>true</UseMaui>

    <ApplicationTitle>LEONI RFID</ApplicationTitle>
    <!-- Package ID Android unique -->
    <ApplicationId>com.leoni.rfid.production</ApplicationId>
    <ApplicationVersion>1</ApplicationVersion>
    <ApplicationDisplayVersion>1.0.0</ApplicationDisplayVersion>

    <!-- API minimum Android supportée -->
    <SupportedOSPlatformVersion>21.0</SupportedOSPlatformVersion>
    <!-- Architectures ARM pour les Zebra MC3300x -->
    <AndroidSupportedTargetArchitectures>arm64-v8a;armeabi-v7a</AndroidSupportedTargetArchitectures>
  </PropertyGroup>
</Project>
```

> 🎓 **Pourquoi `net9.0-android` uniquement ?** Le Zebra MC3300x est un terminal Android. On n'a pas besoin de compiler pour iOS ou Windows. Cela accélère la compilation.

---

## Étape 2 : Installation des Packages NuGet

```xml
<ItemGroup>
  <!-- MVVM : ObservableProperty, RelayCommand -->
  <PackageReference Include="CommunityToolkit.Mvvm" Version="8.3.2" />
  <!-- UI : Animations, Converters, Behaviours -->
  <PackageReference Include="CommunityToolkit.Maui" Version="9.1.1" />
  <!-- Backend : Client Supabase (Auth + DB + Postgrest) -->
  <PackageReference Include="supabase-csharp" Version="0.16.2" />
  <!-- Excel : Import/Export de fichiers .xlsx -->
  <PackageReference Include="ClosedXML" Version="0.104.2" />
  <!-- JSON : Requis par Supabase pour la sérialisation -->
  <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
  <!-- HTTP : Pour les appels REST directs (Admin API) -->
  <PackageReference Include="Microsoft.Extensions.Http" Version="9.0.0" />
  <!-- MAUI Controls -->
  <PackageReference Include="Microsoft.Maui.Controls" Version="9.0.30" />
</ItemGroup>
```

### Rôle de chaque package :

| Package | Pourquoi ? |
|---------|-----------|
| `CommunityToolkit.Mvvm` | Génère automatiquement le code MVVM (`[ObservableProperty]`, `[RelayCommand]`) |
| `CommunityToolkit.Maui` | Helpers UI (animations, converters, snackbars) |
| `supabase-csharp` | Client C# pour Supabase (Auth + Postgrest ORM) |
| `ClosedXML` | Lire/écrire des fichiers Excel sans Microsoft Office |
| `Newtonsoft.Json` | Sérialisation JSON (requis par le client Supabase) |

---

## Étape 3 : Le Point d'Entrée — `MauiProgram.cs`

C'est **le fichier le plus important** pour comprendre l'architecture. Il configure l'Injection de Dépendances :

```csharp
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()              // Classe App = point de départ
            .UseMauiCommunityToolkit()       // Active les helpers du CommunityToolkit
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("Roboto-Regular.ttf", "RobotoRegular");
                fonts.AddFont("Roboto-Bold.ttf", "RobotoBold");
            });

        // ══════════════════════════════════════════════════════════════
        //  SERVICES — Enregistrés en SINGLETON (une seule instance)
        // ══════════════════════════════════════════════════════════════
        builder.Services.AddSingleton<SupabaseService>();    // Connexion DB + Auth
        builder.Services.AddSingleton<IRfidService, RfidService>();  // Matériel RFID
        builder.Services.AddSingleton<ExcelService>();       // Import/Export Excel

        // ══════════════════════════════════════════════════════════════
        //  VIEWMODELS — Enregistrés en TRANSIENT (nouvelle instance à chaque fois)
        // ══════════════════════════════════════════════════════════════
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<DashboardViewModel>();
        builder.Services.AddTransient<ScanViewModel>();
        // ... 9 autres ViewModels

        // ══════════════════════════════════════════════════════════════
        //  PAGES — Enregistrées en TRANSIENT
        // ══════════════════════════════════════════════════════════════
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<DashboardPage>();
        builder.Services.AddTransient<ScanPage>();
        // ... 8 autres Pages

        return builder.Build();
    }
}
```

### 🎓 Singleton vs Transient — Explication

| Type | Comportement | Utilisé pour |
|------|-------------|-------------|
| **Singleton** | 1 seule instance pour toute l'app | `SupabaseService` (garder la même session DB et le même user connecté partout) |
| **Transient** | Nouvelle instance à chaque demande | Pages et ViewModels (formulaires vierges, pas de données résiduelles) |

> **Question soutenance** : "Pourquoi `SupabaseService` est Singleton ?"
> **Réponse** : Parce qu'on veut garder la même connexion à Supabase et la même session utilisateur (`CurrentProfile`) partagée entre toutes les pages. Si c'était Transient, chaque page aurait sa propre instance et l'utilisateur devrait se reconnecter à chaque navigation.

---

## Étape 4 : `App.xaml.cs` — Point de départ de l'application

```csharp
public partial class App : Application
{
    private readonly IServiceProvider _serviceProvider;

    public App(IServiceProvider serviceProvider)
    {
        InitializeComponent();  // Charge App.xaml (styles, couleurs, converters)
        _serviceProvider = serviceProvider;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // Crée la fenêtre principale contenant AppShell
        return new Window(new AppShell(_serviceProvider));
    }
}
```

> 🎓 **Flux de démarrage** :
> ```
> Android démarre → MauiProgram.CreateMauiApp() → App() → AppShell() → LoginPage
> ```

---

## Étape 5 : Configuration Supabase — `Constants.cs`

```csharp
public static class Constants
{
    // ── Supabase LOCAL (Docker sur le réseau LAN de l'usine)
    public const string SupabaseUrl = "http://192.168.1.122:8000";
    public const string SupabaseAnonKey = "eyJ...anon...";         // Clé publique
    public const string SupabaseServiceRoleKey = "eyJ...service..."; // Clé admin (bypass RLS)

    // ── Rôles utilisateurs
    public const string RoleAdmin       = "Admin";
    public const string RoleTechnician  = "Technician";
    public const string RoleMaintenance = "Maintenance";

    // ── Statuts Équipement (nomenclature LEONI réelle)
    public const string StatusActive            = "Active";
    public const string StatusDefect            = "Defect";
    public const string StatusInMaintenance     = "InMaintenance";
    public const string StatusPassive           = "Passive";
    public const string StatusScrapped          = "Scrapped";
    public const string StatusTransferDone      = "TransferDone";
    public const string StatusTransferOngoing   = "TransferOngoing";
    public const string StatusTransferAvailable = "TransferAvailable";

    // Aliases de compatibilité
    public const string StatusRunning = StatusActive;
    public const string StatusBroken  = StatusDefect;
    public const string StatusPaused  = StatusPassive;
    public const string StatusRemoved = StatusScrapped;

    // ── Plants / Sites LEONI
    public static readonly string[] Plants = { "MH", "SB", "MS", "MN", "LTN1", "LTN2", "LTN3" };

    // ── Zebra DataWedge
    public const string DataWedgeAction  = "com.symbol.datawedge.api.ACTION";
    public const string DataWedgeEpcData = "com.symbol.datawedge.data_string";
}
```

### 🎓 Pourquoi 2 clés Supabase ?

| Clé | Rôle | Quand l'utiliser ? |
|-----|------|-------------------|
| `AnonKey` | Clé publique, soumise aux règles RLS | Opérations normales (login, lecture, écriture) |
| `ServiceRoleKey` | Clé admin, **bypass RLS** | Opérations admin (créer un user, vérifier `must_change_password` avant login) |

> ⚠️ La `ServiceRoleKey` ne devrait **jamais** être exposée côté client en production. Ici c'est acceptable car c'est une app interne d'usine, pas une app publique.

---

## Étape 6 : Base de données Supabase

### Tables principales :

```sql
-- Profils utilisateurs (liés à auth.users)
CREATE TABLE profiles (
    id UUID PRIMARY KEY REFERENCES auth.users(id),
    full_name TEXT NOT NULL,
    role TEXT DEFAULT 'Technician',          -- Admin, Technician, Maintenance
    is_active BOOLEAN DEFAULT true,
    must_change_password BOOLEAN DEFAULT true,
    created_at TIMESTAMPTZ DEFAULT NOW()
);

-- Machines / Équipements
CREATE TABLE machines (
    id SERIAL PRIMARY KEY,
    tag_reference TEXT UNIQUE,               -- Code EPC du tag RFID
    standard_equipment_name TEXT NOT NULL,
    plant TEXT,                              -- Site : MH, SB, MS, MN, LTN1...
    area TEXT,
    serial_number TEXT,
    immobilisation_number TEXT,
    cao_number TEXT,
    year_of_construction INTEGER,
    equipment_status TEXT DEFAULT 'Active',
    notes TEXT,
    last_updated TIMESTAMPTZ DEFAULT NOW()
);

-- Journal de traçabilité (chaque scan RFID)
CREATE TABLE scan_events (
    id SERIAL PRIMARY KEY,
    tag_id TEXT,
    machine_id INTEGER REFERENCES machines(id),
    user_id UUID REFERENCES profiles(id),
    event_type TEXT DEFAULT 'Scan',
    timestamp TIMESTAMPTZ DEFAULT NOW(),
    notes TEXT
);

-- Sessions de maintenance (avec chronomètre)
CREATE TABLE maintenance_sessions (
    id SERIAL PRIMARY KEY,
    machine_id INTEGER REFERENCES machines(id),
    technician_id UUID REFERENCES profiles(id),
    started_at TIMESTAMPTZ DEFAULT NOW(),
    ended_at TIMESTAMPTZ,                    -- NULL = en cours
    duration_minutes DOUBLE PRECISION,
    notes TEXT
);

-- Départements / Plants
CREATE TABLE departments (
    id SERIAL PRIMARY KEY,
    code TEXT UNIQUE NOT NULL,
    name TEXT NOT NULL,
    description TEXT
);
```

### Trigger automatique pour créer un profil à chaque inscription :

```sql
CREATE OR REPLACE FUNCTION handle_new_user()
RETURNS TRIGGER AS $$
BEGIN
    INSERT INTO profiles (id, full_name, role)
    VALUES (
        NEW.id,
        COALESCE(NEW.raw_user_meta_data->>'full_name', 'New User'),
        COALESCE(NEW.raw_user_meta_data->>'role', 'Technician')
    );
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER on_auth_user_created
    AFTER INSERT ON auth.users
    FOR EACH ROW EXECUTE FUNCTION handle_new_user();
```

> 🎓 **Pourquoi un trigger ?** Quand l'admin crée un utilisateur via l'API Auth, le profil est automatiquement créé dans la table `profiles` avec les métadonnées (nom, rôle). Pas besoin de faire 2 INSERT séparés.
