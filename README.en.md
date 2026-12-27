<p align="center">
  <img src="src/FMOrigins/Assets/app-logo.png" alt="FM Origins Logo" width="96" height="96" />
</p>

<h1 align="center">FM Origins</h1>

<p align="center">
  <strong>Football Manager 26 / 27 dual citizenship, heritage discovery and national team eligibility desktop app built with .NET 8 and Avalonia UI for Windows.</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet&logoColor=white" alt=".NET 8" />
  <img src="https://img.shields.io/badge/C%23-12-239120?logo=csharp&logoColor=white" alt="C# 12" />
  <img src="https://img.shields.io/badge/Avalonia%20UI-11-8B44AC" alt="Avalonia UI 11" />
  <img src="https://img.shields.io/badge/SQLite-003B57?logo=sqlite&logoColor=white" alt="SQLite" />
  <img src="https://img.shields.io/badge/Platform-Windows%20x64-0078D6?logo=windows&logoColor=white" alt="Windows x64" />
  <img src="https://img.shields.io/badge/License-MIT-indigo" alt="MIT License" />
</p>

<p align="center">
  <a href="README.md">Türkçe</a> · <a href="README.en.md"><strong>English</strong></a>
</p>

---

**Source version:** `1.8.0` (`Directory.Build.props`)  
**Platform:** Windows x64, .NET 8, Avalonia UI 11  
**App name:** FM Origins *(formerly FM Köken Editörü)*  
**Repository:** https://github.com/mburakharput/FM-Origins  

---

## Key Features

- **Modern Dual-Theme & Multi-Version (`FM26` / `FM27`) UI:** Dark / Light theme and **`FM26` / `FM27`** game version selector (both persisted across restarts), responsive layout, resizable side panel, and vector platform logos (**Epic Games** default, Steam, Game Pass).
- **Broad Import & Drag-and-Drop:** Supports `.csv`, **FM Genie Scout `.txt` / `.html`**, `.xml`, and `.sqlite3` files with automatic encoding detection (`UTF-8`, `UTF-16 LE/BE`, `Windows-1254`).
- **Fast Search & Pagination for 161k+ Players:** Indexed normalized SQLite columns (`name_norm`, `nations_norm`, `caps`, `is_regen`), one-click **`×`** clear button, **`Ctrl+F`** / **`Esc`** / **`Ctrl+C`** shortcuts, and **`← Prev` / `Next →`** pagination.
- **Heritage Detection & Multi-Source Research:** Detects likely missing second citizenships from name/surname patterns (e.g. *Ahmet Aslan · Austria → Turkey*); queries **Wikidata**, **EN/TR Wikipedia**, and fallback **Transfermarkt** with a 7-day SQLite cache.
- **Smart Filters, Real Flags & Facepacks:** **`Eligible for national team`** (dual/multi-nation & 0 caps), **`Real / Generated (Newgen)`** filter, full-database country filter, **200+ country flags** (`FlagService`), and full-resolution **`sortitoutsi` facepack** support (`FacepackService`).
- **Batch Approval & International Return:** One-click batch approval (`QuickApproveBatch`, with automatic DB backup) and **`Millî takım dönüşü`** support for players retired from international football (`retired_from_international = false`, `clear_international_caps_lock = true`).
- **FM26 / FM27 Export & Live Companion:** Pre-Game Editor `.xml` (`Save to Editor Data`, automatically targets `Football Manager 26` / `27` and sets `game_version`), `.json` plan, Excel-ready `.csv`, queue search, and an always-on-top **Live Companion Window**. *(Numeric XML version code for FM27 will be verified once released.)*

---

## Encoding Note (International Characters)

- **FM Genie Scout 26g** exports `.csv`, `.txt`, and `.html` using the Windows ANSI (`Windows-1254`) code page, which may flatten characters like `Ș`, `Ə`, or `Þ` into `?`.
- For full Unicode exports across all languages, enable **`Control Panel → Clock and Region → Region → Administrative → Change system locale → Beta: Use Unicode UTF-8 for worldwide language support`** in Windows and restart your PC.

---

## Development & Windows Build

> **Requirements:** Windows x64, `.NET 8 SDK`. *(Optional: Inno Setup 6 for installer builds.)*

```powershell
git clone https://github.com/mburakharput/FM-Origins.git
cd FM-Origins

# Restore dependencies and run unit tests
dotnet restore FMOrigins.sln
dotnet test FMOrigins.sln

# Run in development mode
dotnet run --project src\FMOrigins\FMOrigins.csproj

# Build, test and publish single-file Windows x64 Release EXE + SHA256
powershell -ExecutionPolicy Bypass -File .\build-windows.ps1 -Version "1.8.0"
```

---

## Project Structure

```text
FM-Origins/
├── src/FMOrigins/          # .NET 8 + Avalonia UI 11 desktop application
│   ├── Assets/                  # App logo and multi-resolution icon
│   ├── Models/                  # Player, evidence, review & platform models
│   ├── Services/                # CSV/TXT/HTML, SQLite, Wikidata/Transfermarkt, FM26 bridge, flags & facepacks
│   ├── ViewModels/              # MVVM view models
│   └── Views/                   # Main window and helper dialogs
├── tests/FMOrigins.Tests/  # xUnit unit tests (11/11)
├── installer/                   # Inno Setup Windows installer script
├── scripts/                     # Windows x64 publish script
├── .github/workflows/           # CI and release workflows
├── Directory.Build.props        # Central versioning and safe build settings
├── FMOrigins.sln
├── README.md                    # Turkish documentation
├── README.en.md                 # English documentation
└── LICENSE
```

---

## Security & Privacy

- **Supported Version:** `1.8.x` (actively maintained).
- **Local-First Storage:** Player lists, approval decisions, and audit logs are stored locally in `%LOCALAPPDATA%\FM Origins`.
- **HTTPS Only & Anti-Bot Compliance:** External sources (Wikidata, Wikipedia, Transfermarkt, FIFA) and user-supplied URLs require `https://`; rate limits and bot checks are never bypassed.
- **Safe Build:** `NuGetAudit` (`all` / `low`) and `Deterministic` builds are enabled in `Directory.Build.props`.
- **No Unverified RAM Writes:** Direct memory writes to running FM26 processes remain locked; the app uses official Pre-Game Editor XML exports and the always-on-top Live Companion workflow.
- **Reporting:** Report vulnerabilities privately via GitHub Security Advisories instead of public issues.

---

## License

This project is licensed under the [MIT License](LICENSE).
