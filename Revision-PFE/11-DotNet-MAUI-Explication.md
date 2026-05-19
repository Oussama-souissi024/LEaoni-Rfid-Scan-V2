# 🎓 Comment fonctionne .NET MAUI — Guide de Révision

---

## 1. C'est quoi .NET MAUI ?

**.NET MAUI** = **.NET Multi-platform App UI**

C'est un framework Microsoft qui permet de créer **une seule application** qui tourne sur :
- 📱 **Android**
- 🍎 **iOS**
- 🪟 **Windows**
- 🖥️ **macOS**

> Un seul code C# + XAML → 4 plateformes.

### L'évolution :

```
Xamarin.Forms (2014)  →  .NET MAUI (2022)
      ↑ ancien              ↑ successeur moderne
```

MAUI est le **successeur de Xamarin.Forms**, entièrement réécrit et intégré dans l'écosystème .NET moderne.

---

## 2. Architecture de .NET MAUI

```
┌─────────────────────────────────────────────────────────┐
│                    TON CODE (C# + XAML)                  │
│            Models, ViewModels, Services, Pages           │
├─────────────────────────────────────────────────────────┤
│                    .NET MAUI Framework                   │
│         Controls, Layouts, Navigation, DI, Shell         │
├──────────┬──────────┬──────────┬────────────────────────┤
│ Android  │   iOS    │ Windows  │  macOS                 │
│ Handler  │ Handler  │ Handler  │  Handler               │
│          │          │          │                         │
│ Android  │  UIKit   │  WinUI   │  AppKit                │
│ Views    │  Views   │  Controls│  Controls              │
├──────────┴──────────┴──────────┴────────────────────────┤
│            Système d'Exploitation Natif                  │
└─────────────────────────────────────────────────────────┘
```

### Le concept clé : les **Handlers**

Un `Button` MAUI n'est PAS un vrai bouton. C'est une **abstraction** :
- Sur Android → il devient un `android.widget.Button`
- Sur iOS → il devient un `UIButton`
- Sur Windows → il devient un `Microsoft.UI.Xaml.Controls.Button`

Les **Handlers** font cette traduction automatiquement.

---

## 3. Le cycle de démarrage

```
1. Programme démarre
        ↓
2. MauiProgram.CreateMauiApp()     ← Configure tout (DI, fonts, plugins)
        ↓
3. App.xaml.cs → App()             ← Charge les ressources (styles, couleurs)
        ↓
4. App.CreateWindow()              ← Crée la fenêtre principale
        ↓
5. AppShell                        ← Définit la navigation (menu, routes)
        ↓
6. Première page affichée          ← LoginPage, DashboardPage, etc.
```

### MauiProgram.cs — Le point d'entrée

```csharp
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()         // Quelle classe App utiliser
            .ConfigureFonts(fonts =>   // Enregistrer les polices
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        // Enregistrer les services (Injection de Dépendances)
        builder.Services.AddSingleton<MonService>();
        builder.Services.AddTransient<MaPage>();

        return builder.Build();
    }
}
```

---

## 4. XAML — L'interface graphique

**XAML** = eXtensible Application Markup Language. C'est du **XML** qui décrit l'interface :

```xml
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             Title="Ma Page">

    <!-- StackLayout = empile les éléments verticalement -->
    <VerticalStackLayout Padding="20" Spacing="10">

        <!-- Texte -->
        <Label Text="Bienvenue !"
               FontSize="24"
               HorizontalOptions="Center" />

        <!-- Champ de saisie -->
        <Entry Placeholder="Votre nom"
               Text="{Binding UserName}" />

        <!-- Bouton -->
        <Button Text="Valider"
                Command="{Binding ValidateCommand}"
                BackgroundColor="#512BD4"
                TextColor="White" />

        <!-- Spinner de chargement -->
        <ActivityIndicator IsRunning="{Binding IsBusy}" />

    </VerticalStackLayout>
</ContentPage>
```

### Les Layouts principaux :

| Layout | Comportement |
|--------|-------------|
| `VerticalStackLayout` | Empile verticalement ↓ |
| `HorizontalStackLayout` | Empile horizontalement → |
| `Grid` | Grille avec lignes et colonnes |
| `FlexLayout` | Comme CSS Flexbox |
| `AbsoluteLayout` | Position absolue (x, y) |
| `ScrollView` | Contenu défilable |
| `Frame` / `Border` | Cadre avec ombre/bordure |

### Les Controls principaux :

| Control | Usage |
|---------|-------|
| `Label` | Afficher du texte |
| `Entry` | Champ de saisie (1 ligne) |
| `Editor` | Champ de saisie (multi-lignes) |
| `Button` | Bouton cliquable |
| `ImageButton` | Bouton avec image |
| `Picker` | Liste déroulante (ComboBox) |
| `DatePicker` | Sélecteur de date |
| `Switch` | Toggle on/off |
| `CheckBox` | Case à cocher |
| `ActivityIndicator` | Spinner de chargement |
| `CollectionView` | Liste d'éléments (comme RecyclerView) |
| `RefreshView` | Pull-to-refresh |

---

## 5. DataBinding — La magie de MVVM

Le DataBinding connecte **automatiquement** le XAML au code C# :

### Sens 1 : Code → UI (affichage)

```csharp
// Dans le ViewModel :
[ObservableProperty] private string _userName = "Oussama";
```
```xml
<!-- Dans le XAML : -->
<Label Text="{Binding UserName}" />
<!-- Affiche : "Oussama" -->
<!-- Si UserName change en C# → le Label se met à jour TOUT SEUL -->
```

### Sens 2 : UI → Code (saisie)

```xml
<Entry Text="{Binding Email, Mode=TwoWay}" />
<!-- Quand l'utilisateur tape → Email est mis à jour en C# -->
```

### Les modes de Binding :

| Mode | Direction | Usage |
|------|-----------|-------|
| `OneWay` | Code → UI | Affichage (Label, Image) |
| `TwoWay` | Code ↔ UI | Saisie (Entry, Picker) |
| `OneWayToSource` | UI → Code | Rare |
| `OneTime` | Code → UI (1 fois) | Valeurs statiques |

### Comment ça marche sous le capot :

```
1. Le ViewModel implémente INotifyPropertyChanged
2. Quand une propriété change → événement PropertyChanged déclenché
3. Le framework XAML écoute cet événement
4. Il met à jour le contrôle XAML correspondant

[ObservableProperty] fait tout ça automatiquement !
```

---

## 6. Navigation — Shell

**Shell** est le système de navigation de MAUI. Il gère :
- Le **menu latéral** (Flyout)
- Les **onglets** (TabBar)
- La **pile de navigation** (push/pop)

### Structure Shell :

```xml
<Shell>
    <!-- Menu latéral -->
    <FlyoutItem Title="Accueil" Route="home">
        <ShellContent ContentTemplate="{DataTemplate local:HomePage}" />
    </FlyoutItem>

    <FlyoutItem Title="Profil" Route="profile">
        <ShellContent ContentTemplate="{DataTemplate local:ProfilePage}" />
    </FlyoutItem>
</Shell>
```

### Navigation par code :

```csharp
// Navigation absolue (remplace tout)
await Shell.Current.GoToAsync("//home");

// Navigation relative (empile)
await Shell.Current.GoToAsync("details");

// Retour arrière
await Shell.Current.GoToAsync("..");

// Avec paramètre
await Shell.Current.GoToAsync($"details?id={42}");
```

### Recevoir un paramètre :

```csharp
[QueryProperty(nameof(ItemId), "id")]
public partial class DetailsViewModel : ObservableObject
{
    [ObservableProperty] private int _itemId;
    // Quand on navigue vers "details?id=42" → ItemId = 42
}
```

---

## 7. Injection de Dépendances (DI)

Au lieu de créer les objets avec `new`, on les **enregistre** et le framework les **injecte** :

### Sans DI (mauvais) :
```csharp
public class MaPage
{
    public MaPage()
    {
        var service = new MonService();          / Couplage fort ❌ /
        var vm = new MonViewModel(service);       // Difficile à tester ❌
        BindingContext = vm;
    }
}
```

### Avec DI (bon) :
```csharp
// 1. Enregistrement dans MauiProgram.cs :
builder.Services.AddSingleton<MonService>();
builder.Services.AddTransient<MonViewModel>();
builder.Services.AddTransient<MaPage>();

// 2. Le constructeur DEMANDE ses dépendances :
public class MaPage : ContentPage
{
    public MaPage(MonViewModel vm)  // ← Injecté automatiquement ✅
    {
        BindingContext = vm;
    }
}

public class MonViewModel
{
    public MonViewModel(MonService service)  // ← Injecté automatiquement ✅
    {
        _service = service;
    }
}
```

### Singleton vs Transient vs Scoped :

| Type | Durée de vie | Quand ? |
|------|-------------|---------|
| **Singleton** | Toute l'app (1 instance) | Connexion DB, session user, config |
| **Transient** | À chaque demande (nouvelle instance) | Pages, ViewModels, formulaires |
| **Scoped** | Par "scope" (rare en MAUI) | Plutôt pour ASP.NET |

---

## 8. Cycle de vie d'une page

```
Page créée (constructeur)
        ↓
OnAppearing()          ← La page devient visible → charger les données
        ↓
L'utilisateur interagit
        ↓
OnDisappearing()       ← La page va disparaître → libérer les ressources
        ↓
Page détruite (si Transient)
```

```csharp
public partial class MaPage : ContentPage
{
    protected override void OnAppearing()
    {
        base.OnAppearing();
        // Charger les données ici
        (BindingContext as MonViewModel)?.LoadCommand.Execute(null);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        // Libérer les ressources (timer, matériel, etc.)
    }
}
```

---

## 9. Ressources et Styles

### App.xaml — Ressources globales :

```xml
<Application.Resources>
    <ResourceDictionary>
        <!-- Couleurs -->
        <Color x:Key="Primary">#512BD4</Color>
        <Color x:Key="Danger">#E74C3C</Color>

        <!-- Style réutilisable -->
        <Style x:Key="TitleLabel" TargetType="Label">
            <Setter Property="FontSize" Value="24" />
            <Setter Property="FontAttributes" Value="Bold" />
            <Setter Property="TextColor" Value="{StaticResource Primary}" />
        </Style>
    </ResourceDictionary>
</Application.Resources>
```

### Utilisation :

```xml
<Label Text="Mon Titre" Style="{StaticResource TitleLabel}" />
<Button BackgroundColor="{StaticResource Danger}" />
```

---

## 10. Code spécifique à une plateforme

Parfois on a besoin de code qui n'existe que sur Android (ou iOS) :

### Méthode 1 : Compilation conditionnelle

```csharp
public void FaireQuelqueChose()
{
#if ANDROID
    // Ce code n'existe que sur Android
    Android.Widget.Toast.MakeText(
        Platform.CurrentActivity, "Hello", ToastLength.Short).Show();
#elif IOS
    // Ce code n'existe que sur iOS
#endif
}
```

### Méthode 2 : Dossier `Platforms/`

```
Platforms/
├── Android/
│   ├── MainActivity.cs          ← Point d'entrée Android
│   ├── MainApplication.cs
│   └── MonBroadcastReceiver.cs  ← Code 100% Android
├── iOS/
│   └── AppDelegate.cs           ← Point d'entrée iOS
└── Windows/
    └── App.xaml.cs              ← Point d'entrée Windows
```

Les fichiers dans `Platforms/Android/` ne sont compilés **QUE** pour Android.

---

## 11. Résumé visuel

```
┌─────────────────────────────────────────────┐
│              .NET MAUI App                   │
│                                              │
│  ┌────────────┐   Binding   ┌────────────┐  │
│  │   XAML     │ ←─────────→ │  ViewModel │  │
│  │  (View)    │             │   (C#)     │  │
│  └────────────┘             └──────┬─────┘  │
│                                    │ DI     │
│                              ┌─────▼─────┐  │
│                              │  Service   │  │
│                              │   (C#)     │  │
│                              └─────┬─────┘  │
│                                    │ HTTP   │
│                              ┌─────▼─────┐  │
│                              │  Backend   │  │
│                              │ (Supabase) │  │
│                              └───────────┘  │
│                                              │
│  Enregistré dans MauiProgram.cs (DI)         │
│  Navigue avec Shell.GoToAsync()              │
│  Styles dans App.xaml                        │
└─────────────────────────────────────────────┘
```

### Les 5 concepts fondamentaux à retenir :

| # | Concept | En 1 phrase |
|---|---------|-------------|
| 1 | **XAML** | L'interface graphique décrite en XML |
| 2 | **DataBinding** | Connexion automatique XAML ↔ ViewModel |
| 3 | **MVVM** | Séparer l'UI de la logique métier |
| 4 | **DI** | Les dépendances sont injectées, pas créées manuellement |
| 5 | **Shell** | Le système de navigation (menu, routes, paramètres) |
