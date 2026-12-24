# AGENTS.md — AI Coding Assistant Guide

Welcome! This file gives AI assistants (and new contributors) everything needed to start working in this repository quickly and accurately.

## Project Overview

**Windows 11 Network Monitor** is a portable, unpackaged **WinUI 3** desktop application for Windows 11 / Windows 10 (1809+) that shows live download/upload speeds via:
1. **System tray icon** (`Shell_NotifyIcon`) with custom-drawn speed text and native right-click menu.
2. **Floating taskbar HUD** (`HudWindow`) — borderless, always-on-top, acrylic-backed, DPI-aware window docked over the taskbar or screen edges.
3. **Dashboard & Statistics** (`MainWindow`) — Mica backdrop, live gradient-filled graph (1/5/15 min), 7/30/90-day history chart with 7-day moving average, trend cards, and estimated per-app usage.

## Build, Publish & CI Commands

> **Important:** WinUI 3 XAML compilation works best with **full-framework MSBuild** (`msbuild.exe`, installed via Visual Studio / Build Tools) on Windows, as configured in `.github/workflows/build.yml`. Standard `dotnet build` requires the .NET SDK matching `global.json`.

- **Restore:**
  ```powershell
  dotnet restore Windows11NetworkMonitor.sln
  ```
- **Build (Release, x64):**
  ```powershell
  msbuild Windows11NetworkMonitor.sln /p:Configuration=Release /p:Platform=x64 /m /verbosity:m
  ```
- **Publish self-contained folder (matches CI & Release):**
  ```powershell
  msbuild src/Windows11NetworkMonitor/Windows11NetworkMonitor.csproj /p:Configuration=Release /p:Platform=x64 /p:RuntimeIdentifier=win-x64 /p:SelfContained=true /p:WindowsAppSDKSelfContained=true /p:PublishDir=./publish/ /t:Publish /verbosity:m
  ```
- **Never enable single-file publish** (`PublishSingleFile=true`): WinUI 3 unpackaged apps crash on launch with `0x80040111`.
- **Workflow & local machine note (Dec 2026):**
  - Full builds and publishes are intended to run on **GitHub Actions** (CI installs the `.NET 11 SDK` via `actions/setup-dotnet@v6`).
  - The local system currently has only the **`.NET 11.0.1` runtime** (no `.NET 11 SDK`), so keep local work lightweight (edits, audits, git, docs). For light local testing without installing a full SDK, download/extract a portable build (from CI artifacts or Releases) into `%TEMP%` and run it directly.

## Repository Map

```
src/Windows11NetworkMonitor/
  App.xaml(.cs)                 Single-instance mutex, WM_RESTORE, startup wiring
  MainWindow.xaml(.cs)          Dashboard, live graph, stats/trends, tray/HUD coordination
  Windows11NetworkMonitor.csproj Target framework, NuGet refs, app metadata & version
  app.manifest                  Win32 manifest (keep version aligned with .csproj)
  Models/
    AppSettings.cs              Observable settings model persisted to settings.json
    NetworkAdapterInfo.cs       Adapter snapshot + SpeedSample records
  Services/
    AppColorHelper.cs           Hex/named color parser (avoid name clash with Microsoft.UI.ColorHelper)
    HistoryStore.cs             Thread-safe daily device + per-app usage (usage-history.json)
    NetworkAdapterService.cs    Polls NetworkInterface counters and computes elapsed-time deltas
    PerAppTracker.cs            IPv4+IPv6 TCP/UDP owner-PID enumeration (connection-share estimate)
    SettingsService.cs          Atomic JSON settings persistence + HKCU Run autostart key
    SpeedHistory.cs             Thread-safe O(1) ring buffer + SpeedFormatter
    TaskbarHudPosition.cs       Taskbar/edge docking with measured TrayNotifyWnd width & DPI scaling
    TrayIconService.cs          Shell_NotifyIcon, comctl32 subclass, popup menu, balloons, 1 Hz cache
    UpdateChecker.cs            GitHub Releases API check (validated HTTPS URL, shared HttpClient)
    WifiService.cs              ICMP ping + wlanapi.dll CURRENT_CONNECTION (SSID & signal %)
  Views/
    HudWindow.cs                Floating acrylic HUD with SetWindowRgn rounded corner clipping
    SettingsWindow.xaml(.cs)    Settings UI with live HUD preview & CSV export
docs/
  ARCHITECTURE.md               Detailed component & data-flow overview
  AUDIT_AND_BUGS.md             Security, performance & bug audit log
  ROADMAP.md                    Shipped versions and planned work
.github/workflows/
  build.yml                     PR/push CI build + artifact upload
  release.yml                   Tag (`v*.*.*`) build, zip & GitHub Release creation
```

## Key Architecture & Safety Rules

1. **Thread safety:**
   - `NetworkAdapterService.Changed` fires on a background thread. Always marshal UI updates via `DispatcherQueue.TryEnqueue(...)`.
   - `HistoryStore` and `SpeedHistory` are internally locked (`_sync`).
   - Always call `_settings.ResetDailyIfNeeded()` *before* adding new deltas to `DailyDownloadBytes`/`DailyUploadBytes`.
2. **File persistence:**
   - User data lives in `%LOCALAPPDATA%\Windows11NetworkMonitor\` (`settings.json`, `usage-history.json`, `exports/`).
   - Always write atomically via temp file + `File.Move(tmp, path, overwrite: true)`.
3. **Security rules:**
   - Never pass unvalidated external URLs to `Process.Start(..., UseShellExecute = true)`.
   - Keep the `Run` registry value quoted (CWE-428).
   - Keep CSV export cells sanitized against formula injection (`=`, `+`, `-`, `@`, `\t`, `\r`) (CWE-1236).
   - Keep `TrayIconService.Log` guarded behind `#if DEBUG`.
4. **WinUI 3 & Win32 gotchas:**
   - `FindWindow` cannot see WinUI 3 windows; `App.ActivateExistingInstance()` uses `EnumWindows` + `PostMessage(WM_RESTORE)`.
   - WinUI 3 can re-home the main HWND when hidden to tray; `TrayIconService.Rebind()` handles moving the subclass and icon registration.
   - `SystemIcons.Application.Handle` is invalid in modern .NET for `Shell_NotifyIcon`; use the bundled `.ico` or a drawn icon, and retire old `HICON` handles via the 3-slot ring buffer before `DestroyIcon`.
   - Borderless WinUI 3 HUD windows do not round via `DWMWA_WINDOW_CORNER_PREFERENCE` alone; `HudWindow` uses `DesktopAcrylicBackdrop` + `SetWindowRgn(CreateRoundRectRgn(...))` scaled by `GetDpiForWindow`.
   - `Microsoft.UI.ColorHelper` clashes with `ColorHelper`, so our helper is named `AppColorHelper`.
   - Always stop `DispatcherTimer`s on `Window.Closed` (`HudWindow._repositionTimer`).
   - `.NET 9+/11` passes `GAA_FLAG_INCLUDE_ALL_INTERFACES` in `NetworkInterface.GetAllNetworkInterfaces()`, returning `NotPresent`, tunnel, and NDIS filter pseudo-interfaces — keep those filtered in `NetworkAdapterService.GetAdapters()`.
5. **Performance expectations:**
   - Keep polling cheap: default 1000 ms (range 250–5000 ms).
   - Keep tray icon redraws throttled to ≤ 1 Hz and skip GDI work when formatted speed text is unchanged.
   - Do not allocate new brushes/fonts/bitmaps on every tick in hot loops.
6. **Per-app attribution limitation:**
   - Windows does not expose per-socket byte counters to user mode without a WFP/ETW kernel driver (admin). `PerAppTracker` estimates per-app bytes proportionally to open TCP/UDP connection count using fractional remainder accumulation.

## Code Style & Conventions

- File-scoped namespaces, nullable enabled, implicit usings enabled.
- Services in `Services/`, models in `Models/`, secondary windows in `Views/`.
- Avoid `async void` except for WinUI event handlers.
- Use Conventional Commits (`feat:`, `fix:`, `perf:`, `chore:`, `docs:`).

## Release Checklist

1. Bump `<Version>`, `<AssemblyVersion>`, `<FileVersion>` in `src/Windows11NetworkMonitor/Windows11NetworkMonitor.csproj`.
2. Bump `<assemblyIdentity version="...">` in `src/Windows11NetworkMonitor/app.manifest`.
3. Add a shipped entry at the top of `docs/ROADMAP.md`.
4. Commit and push `main` + an annotated tag `vX.Y.Z` (triggers `.github/workflows/release.yml`).
