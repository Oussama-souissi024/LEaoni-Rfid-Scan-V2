# 📡 LEONI RFID — Industrial Equipment Tracking & Traceability

![.NET MAUI](https://img.shields.io/badge/.NET_MAUI_9-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![Supabase](https://img.shields.io/badge/Supabase-3ECF8E?style=for-the-badge&logo=supabase&logoColor=white)
![Android](https://img.shields.io/badge/Android-3DDC84?style=for-the-badge&logo=android&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=c-sharp&logoColor=white)
![Zebra](https://img.shields.io/badge/Zebra_MC3300x-000000?style=for-the-badge&logo=zebra-technologies&logoColor=white)
![Production](https://img.shields.io/badge/🏭_IN_PRODUCTION-FF6B00?style=for-the-badge)

> **Projet de Fin d'Études (PFE) — Software Engineering / Industrial Mobile Development**
>
> *Application designed and developed for **LEONI Wiring Systems**.*

---

## ⚠️ Production-Grade Application

> **IMPORTANT**: This application is **NOT an academic prototype**. It is **directly deployed and used in production** on LEONI's manufacturing lines.
>
> It addresses a **real and urgent factory need**: replacing manual equipment tracking processes (paper forms, scattered Excel files, error-prone manual entries) with a reliable digital solution leveraging **UHF RFID technology**.
>
> Technicians and maintenance agents use this application **daily** on ruggedized Zebra MC3300x terminals to scan equipment, report defects, manage maintenance interventions with real-time chronometers, and generate activity reports.
>
> Every feature has been validated under real production conditions before integration. The code is built with the reliability and robustness requirements that an operational industrial environment demands.

---

## 📖 Project Context

This project is part of a **Projet de Fin d'Études (PFE)**, but its scope extends well beyond academics. Its main objective is to **digitize and make reliable** the management, installation, and maintenance of industrial equipment (machines, molds) on LEONI's production lines.

### Industrial Problem

- **No traceability**: no reliable history of maintenance interventions or equipment movements.
- **Manual entries**: tedious and error-prone (paper forms, unsynchronized Excel spreadsheets).
- **Unmeasurable maintenance response times** — impossible to know the real duration of interventions.
- **Limited visibility** for production managers on the real-time state of the machine fleet.

### Deployed Solution

The application replaces manual processes with **instant identification via UHF RFID**. Deployed on **Zebra MC3300x ruggedized terminals** with RFID antennas, it allows operators to scan equipment, update statuses in real-time, measure intervention times precisely, and ensure complete traceability.

---

## 🎯 Complete Features

### 🔐 Authentication & Security
- **Secure login** via Supabase Auth (persistent session, JWT tokens).
- **Zero-Knowledge Password system**: admin creates accounts with random temporary passwords. Users define their own password on first login.
- **Post-setup lockout**: once password is set (`must_change_password = false`), the first-login mechanism is locked.
- **Account deactivation**: admin can disable accounts without deletion.

### 👥 Role-Based Access Control (RBAC)

| Role | Permissions |
|------|-------------|
| **👷 Technician** | Scan machines, report defects (Active → Defect), view dashboard and reports. |
| **🔧 Maintenance Agent** | All Technician permissions + start/end maintenance interventions (Defect → InMaintenance → Active) with persistent chronometer + notes. |
| **👑 Administrator** | Full access: user management, department CRUD, import/export Excel, all Maintenance functions. |

### 📡 Native Hardware Integration (Zebra DataWedge)
- Direct exploitation of Zebra PDA **DataWedge** module via **Android Intents** (`BroadcastReceiver`).
- **No heavy SDK** required — lightweight communication via native Android intent system.
- Conditional compilation `#if ANDROID` for platform-specific code.
- Built-in **Mock/Simulation mode** for development without physical hardware.

### 📊 Intelligent RFID Scanner
- Automated analysis of **EPC (Electronic Product Code)** tags.
- Instant machine lookup in Supabase by `tag_reference`.
- **Register new machines** on-the-fly if tag is unknown (created with Passive status).
- **Auto-maintenance prompt**: when a Maintenance agent scans a Defect machine, the app automatically proposes to start maintenance.
- Complete status workflow with traceability:
  ```
  Active (✅)  →  Defect (🔴)  →  InMaintenance (🔧)  →  Active (✅)
       [Technician]      [Maintenance Agent]       [Maintenance Agent]
  
  Additional statuses: Passive (⏸️), Scrapped (❌),
  TransferDone (🔄), TransferOngoing (🔃), TransferAvailable (📦)
  ```

### 🔧 Dedicated Maintenance Module
- **Hub page**: lists Defect machines + machines under active maintenance + recent completed sessions.
- **Dedicated session page** (`MaintenanceSessionPage`): navigated via `machineId` query parameter.
- **Diagnostic notes** at start + **closing notes** at end of each intervention.
- **Persistent chronometer**: timer calculated from `started_at` in database. If the app is closed and reopened, the timer resumes exactly where it was.
- **Automatic recording**: start time, end time, duration in minutes, responsible technician, notes.

### 📈 Real-Time Analytics Dashboard
- Global statistics: total machines, breakdown by status (Active, Defect, InMaintenance, Passive, Scrapped, Transfer*).
- Journal of **10 most recent RFID events** with timestamps.
- Connected user info (name, role, initials).
- Cloud sync indicator.
- Quick navigation buttons to Scan, Machines, Maintenance, Reports, Admin.

### 🏭 Department Management (Admin)
- Full CRUD for departments/plants (code, name, description).
- Departments loaded dynamically from Supabase (`departments` table).
- Plants: MH, SB, MS, MN, LTN1, LTN2, LTN3.

### 📋 Reporting & Excel Export
- **Machine Report**: multi-criteria filtering (department, status, date range).
- **Maintenance Report**: complete intervention history with calculated durations.
- **Aggregated statistics**: total interventions, average duration, cumulative duration.
- **Native Excel export** via `ClosedXML`: professional 2-sheet file (Machines + RFID Events) with automatic status coloring.
- **System sharing**: exported file shareable via Android's native Share API.

### 📥 Excel Import (Admin)
- Bulk machine import from Excel files provided by LEONI.
- Automatic normalization of statuses and departments.
- Test Excel file generation for validation.

### 👤 User Management (Admin)
- Account creation via Supabase Admin API.
- Role modification (Technician ↔ Maintenance ↔ Admin).
- Account activation/deactivation.

---

## 🛠️ Technology Stack & Architecture

### Technologies

| Component | Technology | Version |
|-----------|------------|---------|
| **Mobile Framework** | .NET MAUI | 9.0.30 |
| **Backend (BaaS)** | Supabase (Local Docker / Cloud) | — |
| **Language** | C# | .NET 9 |
| **UI** | XAML | — |
| **ORM** | Postgrest C# | via supabase-csharp 0.16.2 |
| **MVVM Toolkit** | CommunityToolkit.Mvvm | 8.3.2 |
| **UI Toolkit** | CommunityToolkit.Maui | 9.1.1 |
| **Excel** | ClosedXML | 0.104.2 |
| **JSON** | Newtonsoft.Json | 13.0.3 |
| **Hardware** | Zebra DataWedge | — |

### Design Pattern — MVVM (Model-View-ViewModel)

```
View (XAML)      → "Dumb Views" — no business logic, only bidirectional DataBinding.
ViewModel (C#)   → The "brain" of each screen: ObservableProperties, RelayCommands.
Model (C#)       → Data representation + Postgrest ORM mapping + [JsonIgnore] computed properties.
Service (C#)     → Network access (SupabaseService), hardware abstraction (IRfidService), utilities (ExcelService).
```

### Dependency Injection (MauiProgram.cs)

- **Singleton**: `SupabaseService`, `IRfidService`, `ExcelService` — shared instance (DB connection, user session).
- **Transient**: All 12 ViewModels + 11 Pages — fresh instance per navigation.

### Security (Dual Layer)

1. **Front-End RBAC**: Dynamic menu visibility in `AppShell.xaml.cs` via `UpdateAdminVisibility()`.
2. **Back-End RLS**: Row Level Security policies in PostgreSQL.

### Infrastructure

- **Local Supabase (Docker)** on LAN `192.168.1.122:8000` for factory validation with Zebra.
- **Cloud Supabase** available for remote access.
- Scripts included: `start-supabase.ps1`, `stop-supabase.ps1`, `backup-supabase.ps1`, `restore-supabase.ps1`, `configure-supabase-env.ps1`, `fix-supabase-auth.ps1`.

---

## 📂 Project Structure

```text
LeoniRFID/
├── LeoniRFID.sln
├── README.md
├── init-schema.sql / setup_db.sql / deploy-student-pc.sql    # DB schemas
├── start-supabase.ps1 / stop-supabase.ps1                    # Docker Supabase
├── backup-supabase.ps1 / restore-supabase.ps1                # Backup/Restore
│
├── LeoniRFID/                          # .NET MAUI Project
│   ├── MauiProgram.cs                  # DI entry point (Singleton/Transient)
│   ├── App.xaml(.cs)                   # Global app configuration
│   ├── AppShell.xaml(.cs)              # Shell navigation + dynamic RBAC
│   │
│   ├── Models/ (5 files)
│   │   ├── Machine.cs                  # Equipment (tag_reference, serial_number, plant, area, equipment_status, year_of_construction, immobilisation_number, cao_number)
│   │   ├── Profile.cs                  # User profile (role, must_change_password)
│   │   ├── ScanEvent.cs                # RFID scan traceability
│   │   ├── MaintenanceSession.cs       # Maintenance session (chrono, duration, notes)
│   │   └── Department.cs               # Department/Plant (code, name, description)
│   │
│   ├── ViewModels/ (12 files)
│   │   ├── BaseViewModel.cs            # Base class (IsBusy, ErrorMessage, SuccessMessage)
│   │   ├── LoginViewModel.cs           # Auth + Zero-Knowledge Password
│   │   ├── DashboardViewModel.cs       # Real-time statistics + navigation
│   │   ├── ScanViewModel.cs            # Core: RFID scan + workflow + auto-maintenance prompt
│   │   ├── MaintenanceViewModel.cs     # Maintenance hub (lists + navigation to session)
│   │   ├── MaintenanceSessionViewModel.cs  # Dedicated session page (chrono + diagnostic notes)
│   │   ├── MachineListViewModel.cs     # Machine list with multi-filter (status, plant, search)
│   │   ├── MachineDetailViewModel.cs   # Machine detail + edit + quick status change
│   │   ├── ReportViewModel.cs          # Filtered reports + Excel export
│   │   ├── AdminViewModel.cs           # Excel import + administration
│   │   ├── UserManagementViewModel.cs  # User account management
│   │   └── DepartmentViewModel.cs      # Department CRUD (Admin only)
│   │
│   ├── Views/ (11 pages, 22 files)
│   │   ├── LoginPage, DashboardPage, ScanPage
│   │   ├── MaintenancePage, MaintenanceSessionPage
│   │   ├── MachineListPage, MachineDetailPage
│   │   ├── ReportPage, AdminPage, UserManagementPage
│   │   └── DepartmentPage
│   │
│   ├── Services/ (4 files)
│   │   ├── SupabaseService.cs          # Full CRUD (Auth, Machines, Events, Maintenance, Departments, Users)
│   │   ├── IRfidService.cs / RfidService.cs  # RFID abstraction (DataWedge + Mock)
│   │   └── ExcelService.cs             # Import/Export Excel (ClosedXML)
│   │
│   ├── Helpers/
│   │   ├── Constants.cs                # Supabase URLs/keys, roles, statuses, plants, Zebra intents
│   │   └── Converters.cs               # XAML ValueConverters
│   │
│   └── Platforms/Android/              # Native Android code (DataWedgeIntentReceiver)
│
└── Oussama modification/              # Pedagogical documentation (10 files)
    ├── GuideImplementation.md, IntegrationZebraRfid.md
    ├── PassagePhase1Phase2.md, Philosophie-de-mot-de-passe.md
    ├── architecture.md, implementation.md, amélioration.md
    └── Mecanisme.md, ProjectDocumentation.md, ChangementAppliquerParOussama.md
```

---

## 🏭 Production Workflow

### 1. Technician: Report a Defect
```
Scan machine (RFID) → Machine found (Active) → Click "Report Defect"
    → Status: Active → Defect (saved + ScanEvent logged)
    → Machine appears in Maintenance module
```

### 2. Maintenance Agent: Intervention
```
Open Maintenance page → See Defect machines → Tap machine
    → MaintenanceSessionPage opens → Enter diagnostic notes → Click "Start"
    → Status: Defect → InMaintenance + Chrono starts (started_at in DB)
    → Perform physical repair
    → Enter closing notes → Click "End"
    → Status: InMaintenance → Active + Duration recorded + Session archived
```

### 3. Reporting
```
Reports page → Filters (department, dates, status)
    → Machine Report + Maintenance Report with statistics
    → Export Excel → Share via Android Share API
```

---

## 🚀 Installation & Prerequisites

| Component | Required | Details |
|-----------|----------|---------|
| **IDE** | Visual Studio 2022 | v17.8+ with .NET MAUI workload |
| **SDK** | .NET 9 SDK | Auto-installed with VS |
| **Production Terminal** | Zebra MC3300x | RFID UHF + DataWedge configured |
| **Test Terminal** | Android phone (API 21+) | Mock mode for testing without RFID |
| **Backend** | Supabase (Local Docker or Cloud) | SQL scripts provided |

### Local Setup
1. Clone the repository.
2. Open `LeoniRFID.sln` in Visual Studio.
3. Verify Supabase keys in `Helpers/Constants.cs`.
4. Compile and launch in **Debug — Android Local Device** or Emulator.
5. For Zebra: configure DataWedge profile for `com.leoni.rfid.production` (see `IntegrationZebraRfid.md`).

---

## 📊 Database Schema (Supabase / PostgreSQL)

```sql
profiles             -- Users (id UUID, full_name, role, is_active, must_change_password)
machines             -- Equipment (id, tag_reference, standard_equipment_name, plant, area, serial_number, immobilisation_number, cao_number, year_of_construction, equipment_status)
scan_events          -- Traceability journal (tag_id, machine_id, user_id, event_type, timestamp, notes)
maintenance_sessions -- Maintenance sessions (machine_id, technician_id, started_at, ended_at, duration_minutes, notes)
departments          -- Departments/Plants (code, name, description)
```

---

## 📈 Project Metrics

| Metric | Value |
|--------|-------|
| **Pages/Screens** | 11 (Login, Dashboard, Scan, Maintenance, MaintenanceSession, MachineList, MachineDetail, Report, Admin, UserManagement, Department) |
| **ViewModels** | 12 |
| **Models** | 5 (Machine, Profile, ScanEvent, MaintenanceSession, Department) |
| **Services** | 4 (SupabaseService, RfidService, IRfidService, ExcelService) |
| **Equipment Statuses** | 7 (Active, Passive, Defect, InMaintenance, Scrapped, TransferDone, TransferOngoing, TransferAvailable) |
| **RBAC Roles** | 3 (Technician, Maintenance, Admin) |
| **Plants/Sites** | 7 (MH, SB, MS, MN, LTN1, LTN2, LTN3) |
| **Pedagogical docs** | 10 |
| **Target** | Android (arm64-v8a, armeabi-v7a) |

---

## 🎓 Academic & Pedagogical Note

All source code has been **thoroughly commented** with `🎓 Pédagogie PFE` tags explaining: MAUI lifecycle, MVVM pattern, Dependency Injection (Singleton vs Transient), DataBinding, XAML Converters, Android BroadcastReceivers, conditional compilation (`#if ANDROID`), direct REST calls with ServiceRoleKey, and Postgrest ORM mapping.

The `Oussama modification/` folder contains **10 detailed pedagogical documents** covering architecture, implementation, hardware integration, and security philosophy.

---

**🏭 Developed as a Projet de Fin d'Études — Deployed in production at LEONI Wiring Systems.**
*Supervised by: Oussama Souissi*
