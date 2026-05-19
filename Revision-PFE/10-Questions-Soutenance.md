# 🎓 10 — Questions Types de Soutenance & Réponses

## 🏗️ Architecture & Design

### Q1 : "Pourquoi avoir choisi .NET MAUI plutôt que Flutter, React Native ou Kotlin ?"

**Réponse** :
- .NET MAUI permet d'écrire en **C#** (langage enseigné en formation) avec un seul code pour Android/iOS.
- L'intégration **native Android** est facile grâce à la compilation conditionnelle `#if ANDROID` et l'accès direct aux API Android.
- Le Zebra MC3300x utilise **DataWedge** qui communique via des **Intents Android**. MAUI permet d'écrire un `BroadcastReceiver` natif tout en gardant le reste du code cross-platform.
- Le client **Supabase** existe en C# (`supabase-csharp`), ce qui simplifie l'intégration backend.

### Q2 : "Expliquez le pattern MVVM et pourquoi vous l'avez choisi."

**Réponse** :
MVVM sépare l'application en 3 couches :
- **Model** : les données (Machine, Profile, etc.)
- **View** : l'interface XAML (aucune logique métier)
- **ViewModel** : le cerveau (logique métier, état de l'UI)

**Avantages** :
1. **Testabilité** : on peut tester le ViewModel sans l'UI
2. **Maintenabilité** : modifier l'UI sans toucher à la logique
3. **Réutilisabilité** : le même ViewModel pourrait servir pour une version Desktop

La communication se fait par **DataBinding** : le XAML observe les propriétés du ViewModel et se met à jour automatiquement via `INotifyPropertyChanged`.

### Q3 : "Quelle est la différence entre Singleton et Transient ?"

**Réponse** :
- **Singleton** : UNE seule instance pour toute la durée de vie de l'application. Utilisé pour `SupabaseService` car on veut garder la même connexion DB et le même utilisateur connecté partout.
- **Transient** : NOUVELLE instance à chaque fois qu'on en a besoin. Utilisé pour les Pages et ViewModels pour éviter les données résiduelles (ex: un formulaire déjà rempli).

---

## 🔐 Sécurité

### Q4 : "Expliquez le système Zero-Knowledge Password."

**Réponse** :
1. L'admin crée un compte → un mot de passe temporaire **aléatoire** (`Guid.NewGuid()`) est généré
2. Ce mot de passe est envoyé à Supabase Auth → **personne ne le connaît** (ni l'admin, ni l'utilisateur)
3. Le flag `must_change_password = true` est positionné
4. À la première connexion, l'app détecte ce flag et affiche un formulaire "Définir votre mot de passe"
5. L'utilisateur choisit **son propre** mot de passe → `must_change_password = false`
6. Le mécanisme est **verrouillé** définitivement

**Pourquoi ?** L'admin ne connaît jamais le mot de passe réel de l'utilisateur → principe du "Zero Knowledge".

### Q5 : "Pourquoi deux niveaux de sécurité (front + back) ?"

**Réponse** :
- **Front-end (RBAC AppShell)** : masque les menus non autorisés. C'est de la **commodité UX**, pas de la vraie sécurité. Un développeur malveillant pourrait modifier l'APK.
- **Back-end (RLS PostgreSQL)** : même si l'APK est modifié, les requêtes SQL sont bloquées par les politiques RLS côté serveur. C'est la **vraie sécurité**.
- Principe de **défense en profondeur** : plusieurs couches pour maximiser la protection.

### Q6 : "La ServiceRoleKey est dans le code client. C'est une faille ?"

**Réponse** :
En théorie, oui — la `ServiceRoleKey` bypass toutes les politiques RLS. Mais dans notre contexte :
- L'app est **interne à l'usine** (pas distribuée publiquement)
- Les terminaux Zebra sont **contrôlés par l'entreprise**
- En production réelle, cette clé serait idéalement dans un **backend intermédiaire** (API proxy), mais pour un PFE déployé en usine, le compromis est acceptable.

---

## 📡 Matériel & RFID

### Q7 : "Comment le Zebra communique avec l'application ?"

**Réponse** :
1. Le Zebra MC3300x a une application pré-installée appelée **DataWedge**
2. DataWedge gère le matériel RFID et est configuré pour envoyer un **Intent Android** quand un tag est lu
3. Notre app a un **BroadcastReceiver** (`DataWedgeIntentReceiver`) qui écoute ces intents
4. Le BroadcastReceiver extrait le code EPC du tag et déclenche un **événement C#** (`TagReceived`)
5. `RfidService` transmet l'événement au `ScanViewModel` via l'événement `TagScanned`
6. Le ViewModel traite l'EPC : recherche en DB, affichage des infos, actions possibles

**Pas de SDK lourd** — juste des intents Android natifs. C'est léger et fiable.

### Q8 : "Que se passe-t-il si le tag RFID n'est pas dans la base ?"

**Réponse** :
L'app affiche un formulaire d'enregistrement. L'opérateur peut :
1. Saisir le nom de la machine et le département (Plant)
2. Cliquer "Enregistrer" → la machine est créée en DB avec le statut **Passive**
3. Un `ScanEvent` de type "Registered" est enregistré pour la traçabilité

---

## 🔧 Maintenance

### Q9 : "Comment le chronomètre survit à la fermeture de l'app ?"

**Réponse** :
Le timer ne stocke **rien localement**. Voici comment il fonctionne :

1. Quand on commence une maintenance → `started_at = DateTime.UtcNow` est enregistré **en base de données**
2. Le timer visuel ne fait que calculer : `elapsed = DateTime.UtcNow - started_at`
3. Si l'app est fermée et rouverte :
   - Le ViewModel recharge la session active depuis Supabase (`GetActiveMaintenanceAsync`)
   - Il retrouve `started_at` dans la DB
   - Le timer reprend avec la bonne durée

**Exemple** : maintenance démarrée à 10h00, app fermée à 10h30, rouverte à 11h00 → le timer affiche 01:00:00 (pas 00:00:00).

### Q10 : "Pourquoi MainThread.BeginInvokeOnMainThread ?"

**Réponse** :
Le `System.Timers.Timer` exécute son callback sur un **thread secondaire** (background thread). Or, les modifications de l'UI en MAUI/XAML ne peuvent être faites que depuis le **thread principal** (UI thread). `MainThread.BeginInvokeOnMainThread` transfère l'exécution vers le thread principal pour éviter un crash.

---

## 📊 Base de Données

### Q11 : "Pourquoi Supabase plutôt qu'une API REST personnalisée ?"

**Réponse** :
Supabase offre **tout en un** :
- **Auth** : inscription, connexion, JWT tokens, gestion de sessions
- **PostgreSQL** : base de données relationnelle robuste
- **Postgrest** : API REST auto-générée depuis le schéma SQL
- **RLS** : sécurité au niveau des lignes, directement dans PostgreSQL
- **Client C#** : ORM intégré (`supabase-csharp`) avec mapping attributs → colonnes

Pour un PFE, c'est l'idéal : on se concentre sur la **logique métier** plutôt que sur l'infrastructure.

### Q12 : "Expliquez le trigger `handle_new_user`."

**Réponse** :
Quand l'admin crée un utilisateur via l'API Auth Supabase, un enregistrement est créé dans `auth.users`. Le trigger écoute les `INSERT` sur cette table et crée automatiquement un profil dans `profiles` avec les métadonnées (nom, rôle). Sans ce trigger, il faudrait faire 2 opérations séparées à chaque création de compte.

---

## 📋 Reporting

### Q13 : "Comment fonctionne l'export Excel ?"

**Réponse** :
1. On utilise la bibliothèque **ClosedXML** (pas besoin de Microsoft Office)
2. On crée un `XLWorkbook` avec 2 onglets : "Machines" et "RFID Events"
3. Les données sont écrites cellule par cellule avec formatage (couleurs par statut, en-têtes en gras)
4. Le fichier est sauvegardé dans `FileSystem.CacheDirectory` (stockage temporaire Android)
5. L'API `Share.Default.RequestAsync` ouvre le menu de partage natif Android (WhatsApp, Email, Drive...)

---

## 💡 Questions Avancées

### Q14 : "Si vous deviez améliorer le projet, que feriez-vous ?"

**Réponse** :
1. **Mode Offline** : cache SQLite local pour fonctionner sans WiFi, avec synchronisation différée
2. **Notifications Push** : alerter les agents maintenance quand une panne est signalée
3. **API Proxy** : déplacer la `ServiceRoleKey` vers un backend intermédiaire sécurisé
4. **Graphiques** : ajouter des charts dans le Dashboard (LiveCharts ou OxyPlot)
5. **Tests unitaires** : tester les ViewModels avec un Mock de SupabaseService

### Q15 : "Comment testez-vous sans le matériel Zebra ?"

**Réponse** :
L'app intègre un **mode Mock** :
- `RfidService` a une méthode `SimulateScan(string epc)` qui déclenche l'événement `TagScanned` avec un EPC fictif
- La page Scan a un champ "Manual EPC" permettant de taper un code manuellement
- En développement, on utilise un émulateur Android ou un téléphone classique

---

## 📝 Vocabulaire Technique à Maîtriser

| Terme | Définition |
|-------|-----------|
| **MVVM** | Model-View-ViewModel — pattern de séparation des responsabilités |
| **DataBinding** | Liaison automatique entre XAML et ViewModel |
| **DI** | Dependency Injection — injection automatique des dépendances |
| **RBAC** | Role-Based Access Control — contrôle d'accès par rôle |
| **RLS** | Row Level Security — sécurité au niveau des lignes PostgreSQL |
| **BaaS** | Backend as a Service — Supabase fournit Auth + DB + API |
| **ORM** | Object-Relational Mapping — mapping classe C# ↔ table SQL |
| **EPC** | Electronic Product Code — identifiant unique du tag RFID |
| **UHF** | Ultra High Frequency — fréquence des tags RFID (longue portée) |
| **JWT** | JSON Web Token — token d'authentification |
| **Intent** | Message Android inter-applications |
| **BroadcastReceiver** | Composant Android qui écoute les broadcasts système |
| **Source Generator** | Outil du compilateur qui génère du code automatiquement |
| **Observable** | Propriété qui notifie l'UI quand sa valeur change |
| **Lambda** | Expression anonyme : `m => m.Status == "Active"` |
| **Nullable** | Type pouvant être null : `string?`, `DateTime?` |
| **Fire-and-Forget** | `_ = Task` — lancer une tâche sans attendre son résultat |
