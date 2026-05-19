# 🎓 00 — Vue d'Ensemble du Projet LeoniRFID

## Qu'est-ce que ce projet ?

**LeoniRFID** est une application mobile Android développée en **.NET MAUI** pour l'usine **LEONI Wiring Systems**. Elle permet de suivre et tracer les équipements industriels (machines, moules) en utilisant la **technologie RFID UHF** sur des terminaux durcis **Zebra MC3300x**.

> ⚠️ Ce n'est pas un prototype académique — l'application est **utilisée en production réelle** dans l'usine.

---

## Problème Résolu

| Avant (Manuel) | Après (LeoniRFID) |
|---|---|
| Fiches papier pour le suivi | Scan RFID instantané |
| Excel éparpillés non synchronisés | Base de données centralisée (Supabase) |
| Aucun historique de maintenance | Traçabilité complète avec chronomètre |
| Temps d'intervention inconnu | Durée mesurée précisément (persistant en DB) |
| Pas de contrôle d'accès | RBAC : 3 rôles distincts |

---

## Stack Technologique

```
┌─────────────────────────────────────────────────┐
│                    FRONTEND                      │
│  .NET MAUI 9 (C# + XAML)                       │
│  Pattern MVVM (CommunityToolkit.Mvvm 8.3.2)     │
│  Target: Android (arm64-v8a, armeabi-v7a)       │
├─────────────────────────────────────────────────┤
│                    BACKEND                       │
│  Supabase (BaaS) = PostgreSQL + Auth + RLS      │
│  Local: Docker sur 192.168.1.122:8000           │
│  Cloud: slxcwjgargafbvnitact.supabase.co        │
├─────────────────────────────────────────────────┤
│                   MATÉRIEL                       │
│  Zebra MC3300x + DataWedge (Intents Android)    │
│  Tags RFID UHF passifs (EPC)                    │
└─────────────────────────────────────────────────┘
```

---

## Architecture MVVM — Schéma Global

```
┌────────────────┐     DataBinding      ┌──────────────────┐
│   VIEW (XAML)  │ ←──────────────────→ │  VIEWMODEL (C#)  │
│  LoginPage     │   {Binding Email}    │  LoginViewModel   │
│  DashboardPage │   {Binding IsBusy}   │  DashboardVM      │
│  ScanPage      │   Command={...}      │  ScanViewModel    │
│  ...11 pages   │                      │  ...12 VMs        │
└────────────────┘                      └────────┬─────────┘
                                                 │ Injection
                                                 │ de Dépendances
                                        ┌────────▼─────────┐
                                        │  SERVICES (C#)   │
                                        │  SupabaseService  │
                                        │  RfidService      │
                                        │  ExcelService     │
                                        └────────┬─────────┘
                                                 │ HTTP / ORM
                                        ┌────────▼─────────┐
                                        │  MODELS (C#)     │
                                        │  Machine          │
                                        │  Profile          │
                                        │  ScanEvent        │
                                        │  MaintenanceSession│
                                        │  Department       │
                                        └──────────────────┘
```

---

## Les 11 Écrans de l'Application

| # | Page | Rôle Requis | Description |
|---|------|-------------|-------------|
| 1 | `LoginPage` | Tous | Authentification + première connexion (Zero-Knowledge) |
| 2 | `DashboardPage` | Tous | Tableau de bord avec statistiques temps réel |
| 3 | `ScanPage` | Tous | Scanner RFID — cœur métier de l'application |
| 4 | `MachineListPage` | Tous | Liste filtrable de toutes les machines |
| 5 | `MachineDetailPage` | Tous | Détail d'une machine + historique + édition (Admin) |
| 6 | `MaintenancePage` | Maintenance/Admin | Hub de maintenance : machines en panne / en cours |
| 7 | `MaintenanceSessionPage` | Maintenance/Admin | Session de maintenance : chrono + notes |
| 8 | `ReportPage` | Tous | Rapports filtrés + export Excel |
| 9 | `AdminPage` | Admin | Import Excel + administration |
| 10 | `UserManagementPage` | Admin | Gestion des comptes utilisateurs |
| 11 | `DepartmentPage` | Admin | CRUD des départements |

---

## Les 3 Rôles (RBAC)

```
👷 Technician (Technicien)
   ├── Scanner des machines
   ├── Signaler une panne (Active → Defect)
   ├── Consulter le dashboard et les rapports
   └── Voir le détail des machines

🔧 Maintenance (Agent Maintenance)
   ├── Tout ce que le Technicien fait
   ├── Commencer une maintenance (Defect → InMaintenance)
   ├── Terminer une maintenance (InMaintenance → Active)
   └── Chronomètre persistant + notes diagnostic

👑 Admin (Administrateur)
   ├── Tout ce que Maintenance fait
   ├── Gérer les utilisateurs (créer, rôles, activer/désactiver)
   ├── Gérer les départements (CRUD)
   ├── Import/Export Excel
   └── Éditer les machines
```

---

## Les 7 Statuts d'Équipement

```
Active (✅)            → Machine en fonctionnement
Passive (⏸️)           → Machine en pause / nouvellement enregistrée
Defect (🔴)            → Machine en panne (signalée par technicien)
InMaintenance (🔧)     → Maintenance en cours (chrono actif)
Scrapped (❌)          → Machine mise au rebut
TransferDone (🔄)      → Transfert terminé
TransferOngoing (🔃)   → Transfert en cours
TransferAvailable (📦) → Disponible pour transfert
```

---

## Workflow Principal de l'Application

```
                    TECHNICIEN                          AGENT MAINTENANCE
                    ──────────                          ─────────────────
                         │                                     │
                    Scan RFID                                  │
                         │                                     │
                    Machine trouvée                             │
                    Status: Active                              │
                         │                                     │
                  "Signaler Panne"                             │
                         │                                     │
                    Status → Defect ──────────────────→  Voit la machine
                                                        dans son hub
                                                              │
                                                     "Commencer Maintenance"
                                                     + Notes diagnostic
                                                              │
                                                     Status → InMaintenance
                                                     Chrono démarré ⏱️
                                                              │
                                                     Réparation physique
                                                              │
                                                     "Terminer Maintenance"
                                                     + Notes clôture
                                                              │
                                                     Status → Active
                                                     Durée enregistrée ✅
```

---

## Fichiers de Révision — Plan de Lecture

1. **00-Vue-Ensemble.md** ← Vous êtes ici
2. **01-Setup-Projet.md** — Création du projet, dépendances, configuration
3. **02-Architecture-MVVM.md** — Le pattern MVVM expliqué avec le code du projet
4. **03-Models-Database.md** — Les modèles C# et le mapping ORM Supabase
5. **04-Services-DI.md** — La couche Service et l'Injection de Dépendances
6. **05-Authentication.md** — Authentification, Zero-Knowledge Password, Login
7. **06-Scanner-RFID.md** — Intégration matérielle Zebra DataWedge
8. **07-Maintenance.md** — Module maintenance : chrono persistant, sessions, notes
9. **08-Dashboard-Reports.md** — Dashboard, rapports, export Excel
10. **09-RBAC-Navigation.md** — Contrôle d'accès par rôle, AppShell, visibilité dynamique
11. **10-Questions-Soutenance.md** — Questions types et réponses pour la soutenance
