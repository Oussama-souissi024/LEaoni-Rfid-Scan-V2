# 🎓 02 — Architecture MVVM Expliquée

## Qu'est-ce que MVVM ?

**MVVM** = **Model - View - ViewModel**. C'est un pattern de séparation des responsabilités :

| Couche | Responsabilité | Fichiers dans le projet |
|--------|---------------|------------------------|
| **Model** | Données + mapping DB | `Models/*.cs` (Machine, Profile, etc.) |
| **View** | Interface graphique (UI) | `Views/*.xaml` (les écrans) |
| **ViewModel** | Logique métier + état de l'UI | `ViewModels/*.cs` (le "cerveau") |

### Principe clé : **La View ne contient AUCUNE logique métier**

```
❌ MAUVAIS : LoginPage.xaml.cs contient du code de connexion à Supabase
✅ BON : LoginPage.xaml se lie au LoginViewModel via DataBinding
```

---

## La Classe de Base : `BaseViewModel.cs`

Tous les ViewModels héritent de `BaseViewModel` :

```csharp
using CommunityToolkit.Mvvm.ComponentModel;

namespace LeoniRFID.ViewModels;

// ObservableObject = classe de base du CommunityToolkit
// Elle implémente INotifyPropertyChanged automatiquement
public partial class BaseViewModel : ObservableObject
{
    // [ObservableProperty] génère automatiquement :
    // - La propriété publique "IsBusy"
    // - L'événement PropertyChanged quand la valeur change
    // - La notification au XAML pour mettre à jour l'UI
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _title = string.Empty;
    [ObservableProperty] private string _errorMessage = string.Empty;
    [ObservableProperty] private string _successMessage = string.Empty;

    // Helpers pour les messages
    protected void SetError(string msg)   { ErrorMessage = msg; SuccessMessage = ""; }
    protected void SetSuccess(string msg) { SuccessMessage = msg; ErrorMessage = ""; }
    protected void ClearMessages()        { ErrorMessage = ""; SuccessMessage = ""; }
}
```

### 🎓 Ce que `[ObservableProperty]` génère en coulisses :

Quand on écrit :
```csharp
[ObservableProperty] private bool _isBusy;
```

Le compilateur (Source Generator) génère automatiquement :
```csharp
public bool IsBusy
{
    get => _isBusy;
    set
    {
        if (SetProperty(ref _isBusy, value))
        {
            OnPropertyChanged(nameof(IsBusy));
            // Le XAML est notifié → l'UI se met à jour automatiquement
        }
    }
}
```

> C'est le **Source Generator** du `CommunityToolkit.Mvvm` qui fait ça. On écrit 1 ligne, il en génère ~10.

---

## DataBinding : Comment XAML et ViewModel communiquent

### Exemple concret : Page Login

**XAML (LoginPage.xaml)** :
```xml
<ContentPage xmlns:vm="clr-namespace:LeoniRFID.ViewModels">
    <!-- Le BindingContext est le ViewModel injecté -->

    <!-- Champ Email : lié à la propriété Email du ViewModel -->
    <Entry Text="{Binding Email}"
           Placeholder="Adresse email" />

    <!-- Champ Mot de passe -->
    <Entry Text="{Binding Password}"
           IsPassword="True" />

    <!-- Bouton : lié à la commande LoginCommand du ViewModel -->
    <Button Text="Se Connecter"
            Command="{Binding LoginCommand}"
            IsEnabled="{Binding IsNotBusy}" />

    <!-- Spinner visible quand IsBusy = true -->
    <ActivityIndicator IsRunning="{Binding IsBusy}"
                       IsVisible="{Binding IsBusy}" />

    <!-- Message d'erreur -->
    <Label Text="{Binding ErrorMessage}"
           TextColor="Red"
           IsVisible="{Binding ErrorMessage, Converter={StaticResource StringToBoolConverter}}" />
</ContentPage>
```

**ViewModel (LoginViewModel.cs)** :
```csharp
public partial class LoginViewModel : BaseViewModel
{
    private readonly SupabaseService _supabase;

    // Injection de dépendances : Supabase est injecté automatiquement
    public LoginViewModel(SupabaseService supabase)
    {
        _supabase = supabase;
        Title = "Login";
    }

    // Propriétés liées au XAML
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _password = string.Empty;

    // [RelayCommand] génère automatiquement "LoginCommand" et "LoginAsyncCommand"
    [RelayCommand]
    private async Task LoginAsync()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            SetError("Please fill all fields.");
            return;
        }

        IsBusy = true;  // → Le spinner apparaît, le bouton se désactive
        try
        {
            var (success, message) = await _supabase.LoginAsync(Email, Password);
            if (success)
                await Shell.Current.GoToAsync("//dashboard");
            else
                SetError(message);
        }
        finally
        {
            IsBusy = false;  // → Le spinner disparaît
        }
    }
}
```

**Code-Behind (LoginPage.xaml.cs)** — Quasi-vide :
```csharp
public partial class LoginPage : ContentPage
{
    public LoginPage(LoginViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;  // ← C'est la SEULE chose importante ici
    }
}
```

### 🎓 Flux du DataBinding :

```
1. User tape "admin@leoni.com" dans le champ Email
   ↓
2. {Binding Email} met à jour LoginViewModel.Email = "admin@leoni.com"
   ↓
3. User clique "Se Connecter"
   ↓
4. {Binding LoginCommand} appelle LoginViewModel.LoginAsync()
   ↓
5. IsBusy = true → {Binding IsBusy} → ActivityIndicator apparaît
   ↓
6. _supabase.LoginAsync() → appel réseau
   ↓
7. Succès → Shell.Current.GoToAsync("//dashboard")
   OU Échec → ErrorMessage = "..." → {Binding ErrorMessage} → Label rouge
   ↓
8. IsBusy = false → Spinner disparaît
```

---

## [RelayCommand] — Transformer une méthode en commande XAML

```csharp
// Ce que vous écrivez :
[RelayCommand]
private async Task LoadAsync() { ... }

// Ce que le Source Generator produit :
public IAsyncRelayCommand LoadCommand { get; }
// → Utilisable en XAML : Command="{Binding LoadCommand}"
```

### Commande avec paramètre :

```csharp
// ViewModel :
[RelayCommand]
private async Task SelectMachineAsync(Machine machine) { ... }

// XAML :
<CollectionView.ItemTemplate>
    <Button Text="Sélectionner"
            Command="{Binding Source={RelativeSource AncestorType={x:Type vm:MaintenanceViewModel}},
                      Path=SelectMachineCommand}"
            CommandParameter="{Binding .}" />
</CollectionView.ItemTemplate>
```

---

## Converters XAML : Transformer des données pour l'affichage

Fichier `Helpers/Converters.cs` :

```csharp
// Convertit un booléen en "Visible" ou "Collapsed"
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => (bool)value ? true : false;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

// Convertit une string non-vide en true (pour IsVisible)
public class StringToBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => !string.IsNullOrWhiteSpace(value as string);

    public object ConvertBack(...)
        => throw new NotImplementedException();
}
```

Usage en XAML :
```xml
<!-- Déclaration dans App.xaml -->
<Application.Resources>
    <helpers:StringToBoolConverter x:Key="StringToBoolConverter" />
</Application.Resources>

<!-- Usage -->
<Label Text="{Binding ErrorMessage}"
       IsVisible="{Binding ErrorMessage, Converter={StaticResource StringToBoolConverter}}" />
```

---

## Résumé : Les 4 règles d'or du MVVM

1. **La View (XAML) ne contient JAMAIS de logique métier** — seulement du DataBinding
2. **Le ViewModel ne connaît JAMAIS la View** — il expose des propriétés et des commandes
3. **Le Model ne connaît ni la View ni le ViewModel** — il représente les données
4. **Les Services sont injectés dans les ViewModels** — via l'Injection de Dépendances
