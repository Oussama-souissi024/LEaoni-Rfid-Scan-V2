# 🎓 05 — Authentification & Zero-Knowledge Password

## Le Flux de Connexion Complet

```
┌──────────────────────────────────────────────────────────────┐
│  1. Admin crée un compte (UserManagementPage)                │
│     → mot de passe temporaire aléatoire (Guid)               │
│     → must_change_password = true                            │
│     → Le mot de passe temporaire n'est connu par PERSONNE    │
├──────────────────────────────────────────────────────────────┤
│  2. L'utilisateur ouvre l'app pour la première fois           │
│     → Entre son email                                        │
│     → L'app vérifie must_change_password via API Admin        │
│     → Si true : affiche le formulaire "Définir mot de passe" │
├──────────────────────────────────────────────────────────────┤
│  3. L'utilisateur définit SON mot de passe                   │
│     → API Admin met à jour le mot de passe (bcrypt)          │
│     → must_change_password → false (verrouillé)              │
│     → Plus jamais modifiable par ce mécanisme                │
├──────────────────────────────────────────────────────────────┤
│  4. Connexions suivantes                                     │
│     → Login classique email + mot de passe                   │
│     → Navigation vers le Dashboard                           │
└──────────────────────────────────────────────────────────────┘
```

---

## LoginViewModel.cs — Le code complet commenté

```csharp
public partial class LoginViewModel : BaseViewModel
{
    private readonly SupabaseService _supabase;

    public LoginViewModel(SupabaseService supabase)
    {
        _supabase = supabase;
        Title = "Login";
    }

    // ── Propriétés liées au XAML ──
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _password = string.Empty;
    [ObservableProperty] private string _newPassword = string.Empty;
    [ObservableProperty] private string _confirmPassword = string.Empty;
    [ObservableProperty] private bool _isFirstLogin = false;  // Mode "définir mot de passe"

    // ══════════════════════════════════════════════════
    //  VÉRIFICATION PREMIÈRE CONNEXION
    // ══════════════════════════════════════════════════

    [RelayCommand]
    private async Task CheckFirstLoginAsync()
    {
        if (string.IsNullOrWhiteSpace(Email)) return;
        IsBusy = true;
        try
        {
            // Appel API Admin (bypass RLS car l'user n'est pas connecté)
            var mustChange = await _supabase.CheckFirstLoginStatusAsync(Email);

            if (mustChange == true)
            {
                IsFirstLogin = true;  // → Affiche le formulaire "nouveau mot de passe"
            }
            else if (mustChange == false)
            {
                IsFirstLogin = false;  // → Affiche le formulaire login classique
            }
            else
            {
                SetError("Email not found.");
            }
        }
        finally { IsBusy = false; }
    }

    // ══════════════════════════════════════════════════
    //  PREMIÈRE CONNEXION : Définir le mot de passe
    // ══════════════════════════════════════════════════

    [RelayCommand]
    private async Task SetFirstPasswordAsync()
    {
        if (NewPassword != ConfirmPassword)
        {
            SetError("Passwords do not match.");
            return;
        }
        if (NewPassword.Length < 6)
        {
            SetError("Minimum 6 characters.");
            return;
        }

        IsBusy = true;
        try
        {
            var (success, message) = await _supabase.SetFirstPasswordViaAdminAsync(
                Email, NewPassword);

            if (success)
            {
                SetSuccess(message);
                IsFirstLogin = false;  // → Retour au formulaire login
            }
            else
                SetError(message);
        }
        finally { IsBusy = false; }
    }

    // ══════════════════════════════════════════════════
    //  CONNEXION CLASSIQUE
    // ══════════════════════════════════════════════════

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            SetError("Please fill all fields.");
            return;
        }

        IsBusy = true;
        try
        {
            var (success, message) = await _supabase.LoginAsync(Email, Password);
            if (success)
                await Shell.Current.GoToAsync("//dashboard");
            else
                SetError(message);
        }
        finally { IsBusy = false; }
    }
}
```

---

## Zero-Knowledge Password — Pourquoi ?

### Le problème classique :
```
Admin crée un compte → donne le mot de passe au technicien
→ L'admin CONNAÎT le mot de passe
→ Faille de sécurité : l'admin peut se connecter en tant que technicien
```

### La solution Zero-Knowledge :
```
Admin crée un compte → Guid.NewGuid() = mot de passe aléatoire
→ PERSONNE ne connaît ce mot de passe (ni l'admin, ni le technicien)
→ Le technicien définit SON PROPRE mot de passe à la 1ère connexion
→ must_change_password = false → verrouillé définitivement
```

### Comment vérifier `must_change_password` AVANT le login ?

**Problème** : l'utilisateur n'est pas encore connecté → la politique RLS bloque l'accès.

**Solution** : utiliser la `ServiceRoleKey` (bypass RLS) via un appel HTTP direct :

```csharp
public async Task<bool?> CheckFirstLoginStatusAsync(string email)
{
    using var httpClient = new HttpClient();
    // ServiceRoleKey = droits admin, bypass toutes les politiques RLS
    httpClient.DefaultRequestHeaders.Add("apikey", Constants.SupabaseServiceRoleKey);
    httpClient.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", Constants.SupabaseServiceRoleKey);

    // 1. Chercher l'utilisateur par email dans auth.users
    var listResponse = await httpClient.GetAsync(
        $"{Constants.SupabaseUrl}/auth/v1/admin/users");
    // ... trouver le userId par email ...

    // 2. Lire must_change_password depuis la table profiles
    var profileResponse = await httpClient.GetAsync(
        $"{Constants.SupabaseUrl}/rest/v1/profiles?id=eq.{userId}&select=must_change_password");
    // ... retourner la valeur booléenne ...
}
```

> 🎓 **Question soutenance** : "Pourquoi ne pas utiliser le client Supabase C# standard ?"
> **Réponse** : Parce que l'utilisateur n'est pas encore authentifié. Le client standard utilise la `AnonKey` qui est soumise aux politiques RLS. Pour lire un profil sans être connecté, on doit utiliser la `ServiceRoleKey` via un appel HTTP direct.
