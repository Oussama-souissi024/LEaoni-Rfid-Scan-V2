# 🎓 12 — Intégration Supabase : Du Cloud au Local

---

## 1. C'est quoi Supabase ?

**Supabase** est un **Backend as a Service (BaaS)** open-source. C'est une alternative à Firebase (Google), mais basée sur **PostgreSQL** au lieu de NoSQL.

> En résumé : Supabase te donne un **backend complet prêt à l'emploi** sans avoir à coder un serveur toi-même.

### Ce que Supabase fournit gratuitement :

```
┌──────────────────────────────────────────────────────────┐
│                     SUPABASE                              │
│                                                           │
│  📦 PostgreSQL        → Base de données relationnelle     │
│  🔐 Auth              → Inscription, connexion, JWT       │
│  🌐 API REST (Postgrest) → API auto-générée depuis le SQL│
│  🛡️ RLS               → Sécurité au niveau des lignes    │
│  📊 Dashboard Studio  → Interface web pour gérer la DB   │
│  📁 Storage           → Stockage de fichiers (images)    │
│  ⚡ Realtime          → Notifications en temps réel      │
│                                                           │
│  💰 Gratuit en Cloud (limité) ou Self-hosted (illimité)  │
└──────────────────────────────────────────────────────────┘
```

### L'idée clé pour un débutant :

```
Sans Supabase, tu dois :
  1. Installer PostgreSQL                    ← Supabase le fait
  2. Créer un serveur API (ASP.NET, Node.js) ← Supabase le fait (Postgrest)
  3. Coder l'authentification (JWT, bcrypt)   ← Supabase le fait (Auth)
  4. Gérer la sécurité (qui peut lire quoi)   ← Supabase le fait (RLS)
  5. Créer un dashboard d'administration      ← Supabase le fait (Studio)

Avec Supabase, tu te concentres sur TON APP, pas sur l'infrastructure.
```

---

## 2. Pourquoi avoir choisi Supabase ?

### Tableau comparatif des options possibles :

| Critère | PostgreSQL Direct | API Custom (ASP.NET) | Firebase | **Supabase** ✅ |
|---------|:-:|:-:|:-:|:-:|
| **Base de données** | ✅ PostgreSQL | ✅ PostgreSQL | ❌ NoSQL (Firestore) | ✅ PostgreSQL |
| **API REST auto-générée** | ❌ À coder | ❌ À coder | ✅ Automatique | ✅ Automatique (Postgrest) |
| **Authentification** | ❌ À coder | ❌ À coder | ✅ Firebase Auth | ✅ Supabase Auth |
| **Sécurité (RLS)** | ✅ Manuelle | ⚠️ Middleware | ❌ Rules Firebase | ✅ RLS PostgreSQL |
| **Client C# (.NET)** | ⚠️ Npgsql brut | ✅ HttpClient | ❌ Pas de SDK C# | ✅ `supabase-csharp` |
| **Dashboard Admin** | ❌ pgAdmin | ❌ À développer | ✅ Console Firebase | ✅ Studio |
| **Self-hosted (Docker)** | ✅ | ✅ | ❌ Impossible | ✅ Docker Compose |
| **Open Source** | ✅ | ✅ | ❌ Propriétaire Google | ✅ 100% open-source |
| **Temps de mise en place** | 🕐 Plusieurs jours | 🕐 Plusieurs semaines | 🕐 Quelques heures | 🕐 **< 1 heure** |
| **Adapté au PFE** | ⚠️ Trop bas-niveau | ⚠️ Trop de code infra | ⚠️ Pas de SQL | ✅ **Parfait** |

### Pourquoi PAS PostgreSQL direct ?

```
Avec PostgreSQL direct (Npgsql) :
  ❌ L'app mobile se connecte DIRECTEMENT à la DB → faille de sécurité majeure
  ❌ Le mot de passe PostgreSQL est dans le code de l'app
  ❌ Pas d'authentification utilisateur intégrée
  ❌ Pas d'API REST → il faut créer un serveur intermédiaire
  ❌ Impossible sur un réseau mobile (ports bloqués)

Avec Supabase :
  ✅ Communication via API REST (HTTPS) → sécurisé
  ✅ Authentification intégrée (JWT tokens)
  ✅ RLS pour la sécurité des données
  ✅ Fonctionne sur n'importe quel réseau (HTTP standard)
```

### Résumé en 1 phrase :

> **Supabase = PostgreSQL + API REST + Auth + Sécurité**, tout prêt, sans coder de serveur.

---

## 3. Les deux modes de Supabase dans notre projet

### Phase 1 : Supabase Cloud (Développement rapide)

Au début du projet, on a utilisé **Supabase Cloud** (le service en ligne gratuit) :

```
┌──────────────┐        Internet (HTTPS)        ┌──────────────────┐
│  App MAUI    │ ──────────────────────────────→ │  Supabase Cloud  │
│  (Émulateur) │                                 │  supabase.co     │
└──────────────┘                                 └──────────────────┘
```

**Pourquoi Cloud d'abord ?**
- ✅ **Zéro installation** — on crée un projet sur supabase.co et c'est prêt
- ✅ **Rapide pour prototyper** — on se concentre sur l'UI et la logique métier
- ✅ **Accessible partout** — pas besoin d'être sur le même réseau
- ✅ **Dashboard Studio en ligne** — pour voir/modifier les données facilement
- ✅ **Idéal pour tester l'interface** — on accélère le développement UI

```
Étape Cloud :
1. Créer un compte sur supabase.co (gratuit)
2. Créer un "New Project" → nom: LeoniRFID
3. Copier l'URL et les clés (anon + service_role)
4. Les coller dans Constants.cs
5. Exécuter le SQL (init-schema.sql) dans le Studio
6. → L'app fonctionne immédiatement !
```

### Phase 2 : Supabase Local (Production sécurisée)

Pour le **déploiement en usine** avec le Zebra MC3300x, on est passé au **Supabase Local** (Docker) :

```
┌──────────────┐      WiFi LAN (HTTP)     ┌──────────────────────┐
│  Zebra       │ ───────────────────────→ │  Supabase Local      │
│  MC3300x     │    192.168.1.122:8000    │  (Docker sur PC)     │
│  (Usine)     │                          │  PostgreSQL local    │
└──────────────┘                          └──────────────────────┘
```

**Pourquoi passer au Local ?**
- 🔒 **Sécurité** — les données de l'usine restent dans le réseau local
- 🚫 **Pas de dépendance Internet** — l'usine n'a pas besoin d'Internet
- ⚡ **Performance** — requêtes ultra-rapides sur le LAN (< 5ms vs 200ms cloud)
- 🏭 **Souveraineté des données** — LEONI garde le contrôle total
- 💰 **Pas de limites** — pas de quotas du plan gratuit

### Tableau comparatif Cloud vs Local :

| Aspect | Supabase Cloud ☁️ | Supabase Local 🏠 |
|--------|:-:|:-:|
| **Installation** | Aucune (site web) | Docker + configuration |
| **Utilisation** | Phase développement | Phase production usine |
| **Données** | Sur les serveurs Supabase (USA/EU) | Sur le PC de l'usine |
| **Internet requis** | ✅ Oui | ❌ Non (LAN seulement) |
| **Latence** | ~200ms (Internet) | ~5ms (LAN) |
| **Sécurité données** | ⚠️ Données chez un tiers | ✅ Données 100% locales |
| **Coût** | Gratuit (avec limites) | Gratuit (illimité) |
| **Quand l'utiliser** | Prototypage, tests UI | Production réelle |

---

## 4. Comment cloner et installer Supabase Local (Docker)

### Prérequis :
- **Docker Desktop** installé sur Windows (avec WSL2)
- **Git** installé

### Étape 1 : Cloner le dépôt Supabase

```bash
# Créer le dossier de travail
mkdir C:\supabase-local
cd C:\supabase-local

# Cloner le dépôt officiel Supabase (contient le docker-compose.yml)
git clone --depth 1 https://github.com/supabase/supabase.git
cd supabase/docker

# Copier le fichier d'environnement
cp .env.example .env
```

> 🎓 **`--depth 1`** = clone seulement le dernier commit (plus rapide, pas besoin de l'historique).

### Étape 2 : Configurer le fichier `.env`

Le fichier `.env` contient tous les secrets de Supabase. Notre script `configure-supabase-env.ps1` le fait automatiquement :

```powershell
# Les variables clés à configurer :

POSTGRES_PASSWORD=LeoniRFID2024Prod     # Mot de passe PostgreSQL

# JWT Secret : utilisé pour signer les tokens d'authentification
JWT_SECRET=IiNFs2gjFHvG7I4FPBqBGqSgXAlVmq8zTQlZWMRta4U3fSf7axln98KMU6sfgbpr

# Clé publique (anon) : utilisée par l'app pour les opérations normales
ANON_KEY=eyJ...anon...

# Clé admin (service_role) : utilisée pour les opérations admin (bypass RLS)
SERVICE_ROLE_KEY=eyJ...service_role...

# URL d'accès : l'IP du PC sur le réseau LAN de l'usine
SITE_URL=http://192.168.1.122:8000
API_EXTERNAL_URL=http://192.168.1.122:8000

# Mot de passe du Dashboard Studio
DASHBOARD_PASSWORD=LeoniAdmin2024
```

### 🎓 D'où viennent les clés JWT ?

Les clés `ANON_KEY` et `SERVICE_ROLE_KEY` sont des **JWT tokens** générés à partir du `JWT_SECRET` :

```
JWT_SECRET (clé secrète)
    │
    ├──→ Signer { "role": "anon" }           → ANON_KEY
    │    (clé publique, soumise aux règles RLS)
    │
    └──→ Signer { "role": "service_role" }   → SERVICE_ROLE_KEY
         (clé admin, bypass toutes les règles RLS)
```

On peut les générer avec un outil comme `jwt.io` ou notre script `generate-jwt-keys.ps1`.

### Étape 3 : Lancer Supabase avec Docker

```powershell
# Notre script automatisé :
.\start-supabase.ps1

# Ce que le script fait en coulisses :
# 1. Arrête les conteneurs existants (docker compose down)
# 2. Arrête WSL2 proprement (wsl --shutdown) → évite la corruption PostgreSQL
# 3. Lance Docker Desktop si pas déjà ouvert
# 4. Attend que Docker soit prêt
# 5. Lance les conteneurs Supabase (docker compose up -d)
# 6. Vérifie que tout est opérationnel
```

### 🎓 C'est quoi Docker Compose ?

```
Docker = des "boîtes" isolées qui contiennent chacune un logiciel
Docker Compose = un fichier qui décrit PLUSIEURS boîtes à lancer ensemble

Supabase lance ~12 conteneurs :
┌──────────────────────────────────────────────────┐
│  docker compose up -d                             │
│                                                    │
│  📦 supabase-db        → PostgreSQL 15            │
│  📦 supabase-auth      → Service d'authentification│
│  📦 supabase-rest      → API Postgrest (REST)     │
│  📦 supabase-studio    → Dashboard web            │
│  📦 supabase-kong      → API Gateway (port 8000)  │
│  📦 supabase-storage   → Stockage de fichiers     │
│  📦 supabase-realtime  → WebSocket temps réel     │
│  📦 ...autres services                            │
└──────────────────────────────────────────────────┘
```

### Étape 4 : Initialiser le schéma de base de données

```powershell
# Se connecter au Studio web
# → Ouvrir http://localhost:8000 dans le navigateur
# → Login : supabase / LeoniAdmin2024

# Aller dans "SQL Editor" et coller le contenu de init-schema.sql
```

Le fichier `init-schema.sql` crée :

```sql
-- 5 tables
CREATE TABLE profiles (...);           -- Utilisateurs
CREATE TABLE departments (...);        -- Départements
CREATE TABLE machines (...);           -- Machines industrielles
CREATE TABLE scan_events (...);        -- Journal de traçabilité
CREATE TABLE maintenance_sessions (...); -- Sessions de maintenance

-- 1 trigger (création automatique de profil)
CREATE TRIGGER on_auth_user_created ...;

-- Politiques RLS (sécurité)
ALTER TABLE profiles ENABLE ROW LEVEL SECURITY;
CREATE POLICY "Authenticated users can view all profiles" ...;
-- ... une politique par opération par table

-- Données de test
INSERT INTO departments (code, name) VALUES ('LTN1', 'LEONI Tunisie 1'), ...;
INSERT INTO machines (tag_id, name) VALUES ('E200001', 'Machine Coupe A1'), ...;
```

### Étape 5 : Configurer l'app pour pointer vers le Local

Dans `Helpers/Constants.cs` :

```csharp
// ══════════════════════════════════════════════════════════════
// AVANT (Cloud) :
// public const string SupabaseUrl = "https://slxcwjgargafbvnitact.supabase.co";
// public const string SupabaseAnonKey = "eyJ...cloud_anon...";

// APRÈS (Local Docker) :
public const string SupabaseUrl = "http://192.168.1.122:8000";
public const string SupabaseAnonKey = "eyJ...local_anon...";
public const string SupabaseServiceRoleKey = "eyJ...local_service...";
// ══════════════════════════════════════════════════════════════
```

> 🎓 **`192.168.1.122`** = l'IP LAN du PC qui héberge Docker. Le Zebra MC3300x doit être connecté au **même réseau WiFi** pour y accéder.

---

## 5. Comment Supabase est intégré dans l'app

### 🍽️ Analogie : Le restaurant

Avant de voir le schéma technique, comprenons avec une analogie simple :

```
Imagine un restaurant :

  👤 Le client (toi)        = L'app .NET MAUI
  📋 Le serveur (garçon)    = Kong (API Gateway)
  👨‍🍳 Le chef cuisinier     = Postgrest
  🥘 La cuisine             = PostgreSQL (la base de données)
  🔒 Le videur à l'entrée   = Authentification (Auth)
  📜 La carte de membre     = Le JWT Token

  Étape par étape :
  1. Tu arrives au restaurant → le VIDEUR vérifie ta carte de membre (Auth)
  2. Tu demandes un plat au SERVEUR → il prend ta commande (Kong reçoit la requête)
  3. Le serveur transmet au CHEF → le chef sait cuisiner (Postgrest traduit en SQL)
  4. Le chef va chercher les ingrédients en CUISINE → (PostgreSQL exécute le SQL)
  5. Le chef vérifie que tu as le DROIT de commander ce plat → (RLS)
  6. Le plat te revient → (Réponse JSON transformée en objets C#)
```

### Architecture détaillée — Les 4 composants de Supabase

```
┌─────────────────────────────────────────────────────────────────────────┐
│                         SUPABASE (4 composants)                        │
│                                                                         │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐  ┌────────────┐  │
│  │   🔒 AUTH    │  │  🚪 KONG     │  │ 🔄 POSTGREST │  │ 📦 POSTGRES│  │
│  │              │  │              │  │              │  │            │  │
│  │ Vérifie      │  │ Reçoit les   │  │ Traduit les  │  │ Stocke les │  │
│  │ l'identité   │  │ requêtes     │  │ requêtes     │  │ données    │  │
│  │ (email/pass) │  │ HTTP et les  │  │ HTTP en SQL  │  │ (tables)   │  │
│  │              │  │ route vers   │  │              │  │            │  │
│  │ Donne un     │  │ le bon       │  │ GET → SELECT │  │ Vérifie    │  │
│  │ JWT Token    │  │ service      │  │ POST → INSERT│  │ les règles │  │
│  │              │  │              │  │ PATCH→ UPDATE│  │ RLS        │  │
│  │ Port: 9999   │  │ Port: 8000   │  │ DELETE→DELETE│  │            │  │
│  └──────────────┘  └──────────────┘  └──────────────┘  └────────────┘  │
│                                                                         │
│  ← Tous ces composants tournent dans des conteneurs Docker séparés →   │
└─────────────────────────────────────────────────────────────────────────┘
```

#### Rôle de chaque composant :

| Composant | C'est quoi ? | Son rôle dans notre app |
|-----------|-------------|------------------------|
| **🔒 Auth** | Service d'authentification | Vérifie email/mot de passe, crée des JWT tokens, gère les sessions |
| **🚪 Kong** | API Gateway (la porte d'entrée) | Reçoit TOUTES les requêtes sur le port `8000` et les redirige vers Auth ou Postgrest |
| **🔄 Postgrest** | Traducteur HTTP → SQL | Transforme automatiquement `GET /machines` en `SELECT * FROM machines` |
| **📦 PostgreSQL** | La base de données | Stocke les tables (machines, profiles, etc.) et applique les règles de sécurité (RLS) |

### Le voyage d'une requête : étape par étape

Prenons un exemple concret : **l'app veut charger toutes les machines**.

```
Étape 0 — L'UTILISATEUR EST DÉJÀ CONNECTÉ
══════════════════════════════════════════

  L'utilisateur a fait login avant. Supabase Auth lui a donné un JWT Token :
  "eyJhbGciOiJIUzI1NiI..." (une longue chaîne de caractères)

  Ce token est comme un BADGE D'ACCÈS. Il contient :
  - L'ID de l'utilisateur (UUID)
  - Son rôle ("authenticated")
  - La date d'expiration

  Le client supabase-csharp garde ce token en mémoire
  et l'envoie automatiquement avec chaque requête.
```

```
Étape 1 — L'APP ENVOIE LA REQUÊTE
══════════════════════════════════

  Code C# dans le ViewModel :
  var response = await _client.From<Machine>().Get();

  Le client supabase-csharp construit cette requête HTTP :

  ┌─────────────────────────────────────────────────────┐
  │  GET http://192.168.1.122:8000/rest/v1/machines     │
  │                                                      │
  │  Headers (en-têtes) :                                │
  │    apikey: eyJ...anon...       ← "Ma clé d'accès"   │
  │    Authorization: Bearer eyJ...user_jwt...           │
  │                                ↑ "Mon badge d'identité" │
  └─────────────────────────────────────────────────────┘

  Analogie : tu montres ton badge au gardien du bâtiment.
```

### 🚪 C'est quoi Kong ?

**Kong** est un **API Gateway** (passerelle API) — c'est un logiciel open-source très utilisé dans l'industrie.

> **API Gateway = le RÉCEPTIONNISTE d'un bâtiment.**
>
> Imagine un grand bâtiment avec plusieurs bureaux à l'intérieur :
> - Bureau 1 : **Auth** (service d'identité)
> - Bureau 2 : **Postgrest** (service de données)
> - Bureau 3 : **Storage** (service de fichiers)
>
> Sans réceptionniste : tu devrais connaître le numéro de chaque bureau et y aller directement → compliqué et pas sécurisé.
>
> Avec réceptionniste (Kong) : tu arrives à l'accueil (port 8000), tu dis ce que tu veux, et le **réceptionniste t'oriente vers le bon bureau**.

```
SANS API Gateway :                      AVEC API Gateway (Kong) :

App → Auth (port 9999)                  App → Kong (port 8000) → Auth
App → Postgrest (port 3000)                                    → Postgrest
App → Storage (port 5000)                                      → Storage
App → Realtime (port 4000)                                     → Realtime

❌ L'app doit connaître 4 adresses     ✅ L'app connaît 1 SEULE adresse
❌ 4 ports ouverts = 4 risques         ✅ 1 seul port exposé = plus sécurisé
```

**Pourquoi Supabase utilise Kong ?**
- **1 seul point d'entrée** : l'app envoie tout au port `8000`, Kong trie
- **Sécurité** : Kong vérifie la clé API (`apikey`) avant de laisser passer
- **Simplicité** : dans `Constants.cs`, on a UNE seule URL (`http://192.168.1.122:8000`)

> 🎓 En résumé : **Kong = le réceptionniste de Supabase**. L'app ne parle qu'à lui, et il redirige vers le bon service interne.

```
Étape 2 — KONG REÇOIT ET ROUTE
═══════════════════════════════

  Kong écoute sur le port 8000 (le seul port que l'app connaît).
  Il reçoit la requête et regarde le CHEMIN dans l'URL :

  L'URL demandée                    Kong envoie vers
  ────────────────────────────────  ─────────────────
  /rest/v1/machines                → POSTGREST (données)
  /rest/v1/profiles                → POSTGREST (données)
  /auth/v1/token                   → AUTH (connexion)
  /auth/v1/admin/users             → AUTH (gestion users)
  /storage/v1/...                  → STORAGE (fichiers)

  Kong vérifie aussi que la clé API (apikey) est valide.
  Si la clé est fausse → 401 Unauthorized (accès refusé immédiatement).
  Si la clé est bonne  → la requête est transmise au bon service.

  Analogie : le réceptionniste du bâtiment vérifie ton badge,
  puis t'envoie au bon bureau selon ta demande.
```

```
Étape 3 — POSTGREST TRADUIT HTTP → SQL
═══════════════════════════════════════

  Postgrest reçoit :  GET /rest/v1/machines
  Il traduit en SQL :  SELECT * FROM machines;

  D'autres exemples de traduction automatique :

  GET  /rest/v1/machines?status=eq.Defect
    → SELECT * FROM machines WHERE status = 'Defect';

  GET  /rest/v1/machines?order=name.asc&limit=10
    → SELECT * FROM machines ORDER BY name ASC LIMIT 10;

  POST /rest/v1/machines  (avec un body JSON)
    → INSERT INTO machines (tag_reference, name, ...) VALUES (...);

  PATCH /rest/v1/machines?id=eq.5
    → UPDATE machines SET ... WHERE id = 5;

  DELETE /rest/v1/departments?id=eq.3
    → DELETE FROM departments WHERE id = 3;

  Analogie : le chef lit la commande écrite en français
  et la traduit en instructions de cuisine.
```

```
Étape 4 — POSTGRESQL EXÉCUTE ET VÉRIFIE RLS
════════════════════════════════════════════

  PostgreSQL reçoit : SELECT * FROM machines;

  AVANT d'exécuter, il vérifie les politiques RLS :

  ┌─────────────────────────────────────────────────────────┐
  │  POLICY : "Authenticated users can view all machines"   │
  │  FOR SELECT                                             │
  │  USING (auth.role() = 'authenticated')                  │
  │                                                          │
  │  Le JWT contient role = 'authenticated'                 │
  │  → ✅ AUTORISÉ → PostgreSQL retourne les lignes         │
  └─────────────────────────────────────────────────────────┘

  Si l'utilisateur n'était PAS connecté (pas de JWT) :
  → ❌ REFUSÉ → PostgreSQL retourne un tableau vide []

  Analogie : le chef vérifie que tu n'es pas allergique
  avant de te servir le plat.
```

```
Étape 5 — LE RÉSULTAT REVIENT EN JSON
══════════════════════════════════════

  PostgreSQL retourne les lignes → Postgrest les convertit en JSON :

  [
    { "id": 1, "tag_reference": "E200001", "standard_equipment_name": "Machine Coupe A1", "plant": "LTN1", "equipment_status": "Active" },
    { "id": 2, "tag_reference": "E200002", "standard_equipment_name": "Presse Hydraulique B2", "plant": "LTN2", "equipment_status": "Defect" },
    ...
  ]

  Ce JSON voyage : PostgreSQL → Postgrest → Kong → Internet/LAN → App
```

```
Étape 6 — LE CLIENT C# TRANSFORME LE JSON EN OBJETS
════════════════════════════════════════════════════

  Le client supabase-csharp reçoit le JSON et le transforme en objets C# :

  JSON : { "tag_reference": "E200001", "standard_equipment_name": "Machine Coupe A1" }
                    ↓ mapping grâce aux attributs
  C#   : Machine.TagReference = "E200001"
         Machine.StandardEquipmentName = "Machine Coupe A1"

  Comment le mapping fonctionne ?

  [Table("machines")]                          → quelle table SQL
  [Column("tag_reference")]                    → quelle colonne SQL
  public string TagReference { get; set; }     → quelle propriété C#

  Résultat final : List<Machine> avec tous les objets Machine remplis.
  Le ViewModel peut maintenant les afficher dans le XAML !
```

### Schéma récapitulatif complet :

```
  Code C# :  _client.From<Machine>().Get()
      │
      │  Étape 1 : Construire la requête HTTP
      ▼
  ┌──────────────────────────────────────┐
  │  GET /rest/v1/machines               │
  │  apikey: eyJ...anon...               │
  │  Authorization: Bearer eyJ...jwt...  │
  └──────────────┬───────────────────────┘
                 │
                 │  HTTP via WiFi LAN (192.168.1.122:8000)
                 ▼
  ┌──────────────────────────────────────┐
  │  🚪 KONG (porte d'entrée)            │ Étape 2 : Vérifier + router
  │  "C'est une requête /rest → Postgrest│
  └──────────────┬───────────────────────┘
                 │
                 ▼
  ┌──────────────────────────────────────┐
  │  🔄 POSTGREST (traducteur)           │ Étape 3 : HTTP → SQL
  │  GET /machines → SELECT * FROM ...   │
  └──────────────┬───────────────────────┘
                 │
                 ▼
  ┌──────────────────────────────────────┐
  │  📦 POSTGRESQL (la base de données)  │ Étape 4 : Exécuter + vérifier RLS
  │  ✅ RLS OK → retourne les données    │
  └──────────────┬───────────────────────┘
                 │
                 │  Remonte le chemin inverse
                 ▼
  ┌──────────────────────────────────────┐
  │  JSON → List<Machine>               │ Étape 5-6 : JSON → Objets C#
  │  Machine.TagReference = "E200001"    │
  │  Machine.Name = "Machine Coupe A1"  │
  └──────────────────────────────────────┘
```

### Le code C# correspondant à chaque opération :

```csharp
// ══════════════════════════════════════════════════════════════
// 1. INITIALISATION — Créer la connexion à Supabase
// ══════════════════════════════════════════════════════════════
_client = new Supabase.Client(
    Constants.SupabaseUrl,       // "http://192.168.1.122:8000" (adresse de Kong)
    Constants.SupabaseAnonKey,   // Clé publique JWT (apikey)
    new Supabase.SupabaseOptions { AutoConnectRealtime = false }
);
// → À ce stade, aucune requête n'est envoyée.
// → Le client est juste configuré et prêt.

// ══════════════════════════════════════════════════════════════
// 2. AUTHENTIFICATION — Se connecter (obtenir un JWT Token)
// ══════════════════════════════════════════════════════════════
var session = await _client.Auth.SignIn(email, password);
// → Kong route vers Auth
// → Auth vérifie email/password dans la table auth.users
// → Si OK : retourne un JWT Token (le "badge")
// → Le client le garde en mémoire et l'envoie automatiquement après

// ══════════════════════════════════════════════════════════════
// 3. LIRE — Charger toutes les machines (SELECT)
// ══════════════════════════════════════════════════════════════
var response = await _client.From<Machine>().Get();
List<Machine> machines = response.Models.ToList();
// → GET /rest/v1/machines
// → Kong → Postgrest → "SELECT * FROM machines" → PostgreSQL
// → JSON revient → transformé en List<Machine>

// ══════════════════════════════════════════════════════════════
// 4. LIRE AVEC FILTRE — Machines en panne seulement (WHERE)
// ══════════════════════════════════════════════════════════════
var broken = await _client.From<Machine>()
    .Where(m => m.EquipmentStatus == "Defect")
    .Get();
// → GET /rest/v1/machines?equipment_status=eq.Defect
// → Postgrest → "SELECT * FROM machines WHERE equipment_status = 'Defect'"

// ══════════════════════════════════════════════════════════════
// 5. LIRE UN SEUL — Chercher par tag RFID (Single)
// ══════════════════════════════════════════════════════════════
var machine = await _client.From<Machine>()
    .Where(m => m.TagReference == "E200001")
    .Single();
// → GET /rest/v1/machines?tag_reference=eq.E200001
// → Retourne 1 Machine ou null

// ══════════════════════════════════════════════════════════════
// 6. CRÉER — Nouvelle machine (INSERT)
// ══════════════════════════════════════════════════════════════
var newMachine = new Machine {
    TagReference = "E200099",
    StandardEquipmentName = "Nouvelle Presse",
    Plant = "LTN1",
    EquipmentStatus = "Active"
};
await _client.From<Machine>().Insert(newMachine);
// → POST /rest/v1/machines
// → Body JSON : { "tag_reference": "E200099", ... }
// → Postgrest → "INSERT INTO machines (...) VALUES (...)"

// ══════════════════════════════════════════════════════════════
// 7. MODIFIER — Changer le statut (UPDATE)
// ══════════════════════════════════════════════════════════════
machine.EquipmentStatus = "Defect";
await _client.From<Machine>().Update(machine);
// → PATCH /rest/v1/machines?id=eq.5
// → Body JSON : { "equipment_status": "Defect" }
// → Postgrest → "UPDATE machines SET equipment_status = 'Defect' WHERE id = 5"

// ══════════════════════════════════════════════════════════════
// 8. SUPPRIMER (DELETE)
// ══════════════════════════════════════════════════════════════
await _client.From<Department>().Where(d => d.Id == 3).Delete();
// → DELETE /rest/v1/departments?id=eq.3
// → Postgrest → "DELETE FROM departments WHERE id = 3"
```

### 🎓 Résumé en 1 tableau — Ce que le code C# déclenche :

| Code C# | Requête HTTP | SQL généré par Postgrest |
|---------|-------------|--------------------------|
| `_client.From<Machine>().Get()` | `GET /rest/v1/machines` | `SELECT * FROM machines` |
| `.Where(m => m.Status == "Defect").Get()` | `GET /machines?status=eq.Defect` | `SELECT * FROM machines WHERE status = 'Defect'` |
| `.Insert(newMachine)` | `POST /rest/v1/machines` | `INSERT INTO machines VALUES (...)` |
| `.Update(machine)` | `PATCH /machines?id=eq.5` | `UPDATE machines SET ... WHERE id = 5` |
| `.Delete()` | `DELETE /machines?id=eq.3` | `DELETE FROM machines WHERE id = 3` |
| `_client.Auth.SignIn(email, pw)` | `POST /auth/v1/token` | Vérifie dans `auth.users` |

---

## 6. Sécurité : Row Level Security (RLS)

### C'est quoi RLS ?

**RLS = Row Level Security** = des règles PostgreSQL qui contrôlent **qui peut voir/modifier quelles lignes** :

```sql
-- Activer RLS sur la table machines
ALTER TABLE machines ENABLE ROW LEVEL SECURITY;

-- Règle : seuls les utilisateurs connectés peuvent lire les machines
CREATE POLICY "auth_select" ON machines
    FOR SELECT                              -- Pour la lecture
    USING (auth.role() = 'authenticated');   -- Condition : être connecté
```

### Sans RLS vs Avec RLS :

```
SANS RLS :
  Requête de n'importe qui → PostgreSQL retourne TOUTES les données
  → Pas de sécurité ❌

AVEC RLS :
  Requête avec AnonKey (non connecté) → PostgreSQL retourne RIEN
  Requête avec JWT (connecté)          → PostgreSQL retourne les données autorisées
  → Sécurisé ✅
```

### Les politiques de notre projet :

```sql
-- PROFILES : chacun peut lire tous les profils (pour afficher les noms)
CREATE POLICY "view_profiles" ON profiles
    FOR SELECT USING (auth.role() = 'authenticated');

-- PROFILES : chacun ne peut modifier QUE son propre profil
CREATE POLICY "update_own_profile" ON profiles
    FOR UPDATE USING (auth.uid() = id);
    --                 ↑ l'UUID de l'utilisateur connecté
    --                           ↑ l'UUID de la ligne

-- MACHINES : tous les connectés peuvent lire, créer, modifier, supprimer
CREATE POLICY "view_machines" ON machines
    FOR SELECT USING (auth.role() = 'authenticated');
CREATE POLICY "insert_machines" ON machines
    FOR INSERT WITH CHECK (auth.role() = 'authenticated');
```

---

## 7. Tableau comparatif final : App SANS vs AVEC Supabase

| Aspect | Sans Supabase (PostgreSQL direct) | Avec Supabase |
|--------|:-:|:-:|
| **Connexion à la DB** | `Npgsql` direct → mot de passe dans le code ❌ | API REST + JWT → sécurisé ✅ |
| **Authentification** | À coder soi-même (bcrypt, sessions, JWT) | `_client.Auth.SignIn()` → 1 ligne ✅ |
| **API REST** | Créer un serveur ASP.NET ou Express.js | Auto-générée par Postgrest ✅ |
| **Sécurité** | Middleware à coder | RLS intégré dans PostgreSQL ✅ |
| **Admin Dashboard** | pgAdmin (peu pratique) | Studio web moderne ✅ |
| **Temps de développement** | +2-3 semaines pour l'infrastructure | Prêt en < 1 heure ✅ |
| **Gestion utilisateurs** | Tables custom + hash + tokens | `Auth.Admin.CreateUser()` ✅ |
| **Self-hosted** | ✅ PostgreSQL local | ✅ Docker Compose |
| **Code serveur nécessaire** | ✅ Oui (ASP.NET minimum) | ❌ Non, zéro serveur |
| **Mapping C# ↔ DB** | Entity Framework ou Dapper | `[Table("machines")]` + Postgrest ✅ |

### En résumé pour l'étudiant(e) :

```
Sans Supabase :
  → Tu dois coder : serveur API + auth + sécurité + dashboard
  → Temps : semaines de travail sur l'infrastructure
  → Focus : 70% infrastructure, 30% fonctionnalités

Avec Supabase :
  → Tu codes UNIQUEMENT l'app mobile
  → Temps : < 1 heure pour le backend
  → Focus : 10% infrastructure, 90% fonctionnalités ← C'est ça le but du PFE
```

---

## 8. Résumé : La transition Cloud → Local

```
Phase 1 — DÉVELOPPEMENT (Supabase Cloud ☁️)
──────────────────────────────────────────────
  ✅ Créer un projet sur supabase.co
  ✅ Copier les clés dans Constants.cs
  ✅ Développer l'UI et la logique métier rapidement
  ✅ Tester sur l'émulateur Android
  ⏱️ En quelques minutes, l'app est connectée

                    ↓ Migration ↓

Phase 2 — PRODUCTION USINE (Supabase Local 🏠)
──────────────────────────────────────────────
  ✅ Cloner le dépôt Supabase Docker
  ✅ Configurer le .env (clés JWT, IP locale)
  ✅ docker compose up -d
  ✅ Exécuter init-schema.sql dans le Studio
  ✅ Changer l'URL dans Constants.cs → IP locale
  ✅ Déployer sur le Zebra MC3300x
  🔒 Les données restent dans le réseau de l'usine
```

### Ce qui change entre Cloud et Local :

```csharp
// SEULES ces 3 lignes changent dans Constants.cs :
// Cloud :
public const string SupabaseUrl = "https://slxcwjgargafbvnitact.supabase.co";
public const string SupabaseAnonKey = "eyJ...cloud...";
public const string SupabaseServiceRoleKey = "eyJ...cloud...";

// Local :
public const string SupabaseUrl = "http://192.168.1.122:8000";
public const string SupabaseAnonKey = "eyJ...local...";
public const string SupabaseServiceRoleKey = "eyJ...local...";

// → Le reste du code (Services, ViewModels, Views) ne change PAS.
// → C'est la puissance de l'abstraction : on change le backend sans toucher l'app.
```
