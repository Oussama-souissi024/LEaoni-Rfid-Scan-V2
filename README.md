# 📡 LEONI RFID V2 — Industrial Equipment Tracking (100% Offline)

![.NET MAUI](https://img.shields.io/badge/.NET_MAUI_9-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![SQLite](https://img.shields.io/badge/SQLite-003B57?style=for-the-badge&logo=sqlite&logoColor=white)
![Android](https://img.shields.io/badge/Android-3DDC84?style=for-the-badge&logo=android&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=c-sharp&logoColor=white)
![Zebra](https://img.shields.io/badge/Zebra_MC3300x-000000?style=for-the-badge&logo=zebra-technologies&logoColor=white)
![Production](https://img.shields.io/badge/🏭_IN_PRODUCTION-FF6B00?style=for-the-badge)

> **Projet de Fin d'Études (PFE) — Software Engineering / Industrial Mobile Development**
>
> *Application designed and developed for **LEONI Wiring Systems**.*

---

## ⚠️ V2: 100% Offline & Hardware Locked

> **IMPORTANT UPDATE (V2)**: This application has been entirely redesigned to operate in **100% Offline Mode** using a local SQLite database. It addresses the reality of unstable factory Wi-Fi networks by completely decoupling from cloud/network constraints.
>
> **Security Enhancement**: The application features strict **Hardware Locking**. It will *only* accept RFID scans from one specifically authorized Zebra MC3300x terminal (`AllowedScannerId = MC3300R243465230219`). This ensures strict hardware traceability and prevents unauthorized usage on personal devices.

---

## 📖 Project Context

This project digitizes and makes reliable the management, installation, and maintenance of industrial equipment (machines, molds) on LEONI's production lines.

### Industrial Problem

- **No traceability**: no reliable history of maintenance interventions.
- **Manual entries**: tedious and error-prone.
- **Network instability**: factory floors often have dead zones where cloud-dependent apps fail.
- **Unmeasurable maintenance response times** — impossible to know the real duration of interventions.

### Deployed Solution (V2)

Deployed on **Zebra MC3300x ruggedized terminals**, the app uses **UHF RFID** for instant identification. With its **100% SQLite backend**, it guarantees zero latency and 100% uptime regardless of network conditions. Every scan event registers the hardware ID (`ScannerId`) to ensure absolute traceability.

---

## 🎯 Complete Features

### 🔐 Authentication & Security (Offline)
- **Local SQLite Auth**: Login natively against the local database.
- **Hardware Lock**: Scans are ignored if the device's hardware ID does not match the authorized Zebra terminal.
- **Hardware Traceability**: Every RFID event records the `ScannerId` (which PDA performed the scan).
- **Default Seed Accounts**: SQLite automatically seeds Admin, Technician, and Maintenance accounts upon first launch.

### 👥 Role-Based Access Control (RBAC)

| Role | Permissions |
|------|-------------|
| **👷 Technician** | Scan machines, report defects (Active → Defect), view dashboard and reports. |
| **🔧 Maintenance Agent** | All Technician permissions + start/end maintenance interventions (Defect → InMaintenance → Active) with persistent chronometer + notes. |
| **👑 Administrator** | Full access: user management, department CRUD, import/export Excel, all Maintenance functions. |

### 📡 Native Hardware Integration (Zebra DataWedge)
- Direct exploitation of Zebra PDA **DataWedge** module via **Android Intents** (`BroadcastReceiver`).
- Validates the hardware ID (`DeviceInfo.Current.Name`) before accepting any broadcast intent.
- Transmits data via Tuples `(Tag_EPC, ScannerId)` to ensure traceability deep into the business logic.

### 📊 Intelligent RFID Scanner
- Automated analysis of **EPC (Electronic Product Code)** tags.
- Instant machine lookup in local SQLite by `tag_reference`.
- **Register new machines** on-the-fly if tag is unknown.
- Complete status workflow with traceability:
  ```
  Active (✅)  →  Defect (🔴)  →  InMaintenance (🔧)  →  Active (✅)
       [Technician]      [Maintenance Agent]       [Maintenance Agent]
  ```

### 🔧 Dedicated Maintenance Module
- **Hub page**: lists Defect machines + machines under active maintenance.
- **Dedicated session page** (`MaintenanceSessionPage`): Diagnostic notes + persistent chronometer.
- **Automatic recording**: start time, end time, duration in minutes, responsible technician.

### 📈 Real-Time Analytics Dashboard
- Global statistics: total machines, breakdown by status.
- Journal of **10 most recent RFID events** with timestamps.
- Zero loading time (local SQLite queries).

### 📋 Reporting & Native Excel Export
- **Machine Report**: multi-criteria filtering (department, status, date range).
- **Maintenance Report**: complete intervention history with calculated durations.
- **Native Excel export** via `ClosedXML`: professional 2-sheet file shareable via Android's native Share API.

---

## 🛠️ Technology Stack & Architecture

### Technologies

| Component | Technology | Version |
|-----------|------------|---------|
| **Mobile Framework** | .NET MAUI | 9.0.30 |
| **Backend (Offline)** | SQLite | sqlite-net-pcl 1.9.172 |
| **Language** | C# | .NET 9 |
| **UI** | XAML | — |
| **MVVM Toolkit** | CommunityToolkit.Mvvm | 8.3.2 |
| **Excel** | ClosedXML | 0.104.2 |
| **Hardware** | Zebra DataWedge | — |

### Design Pattern — MVVM & Dependency Injection

```
View (XAML)      → "Dumb Views" — no business logic.
ViewModel (C#)   → The "brain": ObservableProperties, RelayCommands.
IDataService     → Abstraction layer. ViewModels don't know it's SQLite.
SqliteDataService→ The concrete implementation handling all DB operations.
```

### Dependency Injection (MauiProgram.cs)
- **Singleton**: `IDataService` (resolves to `SqliteDataService`), `IRfidService`, `ExcelService`.
- **Transient**: All 12 ViewModels + 11 Pages.

---

## 📂 Project Structure

```text
LeoniRFID/
├── LeoniRFID.sln
├── README.md
├── LeoniRFID/                          # .NET MAUI Project
│   ├── MauiProgram.cs                  # DI entry point (IDataService → SqliteDataService)
│   ├── AppShell.xaml(.cs)              # Shell navigation + dynamic RBAC
│   │
│   ├── Models/
│   │   ├── Local/                      # SQLite-specific Models (LocalMachine, LocalProfile...)
│   │   └── Machine, Profile, ScanEvent, MaintenanceSession, Department
│   │
│   ├── ViewModels/ (12 files)
│   │   ├── BaseViewModel, LoginViewModel, DashboardViewModel
│   │   ├── ScanViewModel, MaintenanceViewModel, MaintenanceSessionViewModel
│   │   ├── MachineListViewModel, MachineDetailViewModel, ReportViewModel
│   │   └── AdminViewModel, UserManagementViewModel, DepartmentViewModel
│   │
│   ├── Views/ (11 pages, 22 files)
│   │
│   ├── Services/
│   │   ├── IDataService.cs             # Database abstraction interface
│   │   ├── SqliteDataService.cs        # 100% Offline Database implementation
│   │   ├── IRfidService.cs / RfidService.cs  # RFID abstraction
│   │   └── ExcelService.cs             # Import/Export Excel
│   │
│   ├── Helpers/
│   │   └── Constants.cs                # AllowedScannerId, Roles, Statuses
│   │
│   └── Platforms/Android/              
│       └── DataWedgeIntentReceiver.cs  # Zebra intent listener + Hardware Lock
│
└── Revision-PFE/                       # V2 Documentation
    ├── Sqlite.md                       # Documentation of the 100% Offline migration
    └── 12-IntegrationSupabase.md       # (Legacy) Online architecture reference
```

---

## 🚀 Installation & Prerequisites

1. Clone the repository.
2. Open `LeoniRFID.sln` in Visual Studio 2022 (.NET MAUI workload required).
3. Connect your Android phone or Zebra terminal via USB (Debugging enabled).
4. **Important**: To test on a regular smartphone, you can log in and browse data, but **RFID scanning will be ignored** unless your device name matches `Constants.AllowedScannerId`.
5. Compile and launch. SQLite will auto-seed default data upon first launch.

---

## 📊 Database Schema (SQLite)

```sql
profiles             -- id, email, password, full_name, role, is_active
machines             -- id, tag_reference, standard_equipment_name, plant, area, equipment_status
scan_events          -- id, tag_id, machine_id, user_id, event_type, timestamp, scanner_id
maintenance_sessions -- id, machine_id, technician_id, started_at, ended_at, duration_minutes, notes
departments          -- id, code, name, description
```

---

## 🎓 Academic & Pedagogical Note

All source code has been **thoroughly commented** with `🎓 Pédagogie PFE` tags explaining: MAUI lifecycle, MVVM pattern, Dependency Injection (Singleton vs Transient), Inversion of Control (`IDataService`), Android BroadcastReceivers, and strict hardware locking logic.

The `Revision-PFE/` folder contains detailed Markdown documents explaining the transition from Cloud (Supabase) to 100% Offline (SQLite) to overcome factory constraints.

---

**🏭 Developed as a Projet de Fin d'Études — Deployed in production at LEONI Wiring Systems.**
*Supervised by: Oussama Souissi*
