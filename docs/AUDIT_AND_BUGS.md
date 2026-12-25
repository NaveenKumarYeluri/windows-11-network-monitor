# Security, Performance & Bug Audit (December 2026)

This document tracks every security finding, bug, and performance issue identified during the December 2026 full-codebase audit, along with its root cause and resolution.

## Security Findings

| ID | Severity | Location | Issue | Fix | Status |
|---|---|---|---|---|---|
| SEC-1 | High | `Services/UpdateChecker.cs`, `MainWindow.xaml.cs` | `html_url` from the GitHub Releases API JSON was passed directly to `Process.Start` with `UseShellExecute = true` without verifying scheme or host. | Validate `html_url` is an absolute `https://` URI pointing to `github.com/NaveenKumarYeluri/windows-11-network-monitor` (falling back to `ReleasesUrl`), and re-validate before calling `Process.Start`. | Fixed |
| SEC-2 | Medium | `Services/SettingsService.cs`, `Services/HistoryStore.cs` | `File.WriteAllText` overwrites `settings.json` and `usage-history.json` in place; a crash or power loss mid-write truncates/corrupts user data. | Write to a sibling temporary file (`*.tmp`) and atomically swap into place with `File.Move(tmp, target, overwrite: true)`. | Fixed |
| SEC-3 | Low | `app.manifest` | Stale `assemblyIdentity` version (`1.5.1.0`) out of sync with `.csproj` (`1.6.1.0`). | Align `app.manifest` version with the project version. | Fixed |
| SEC-4 | Low | `Services/TrayIconService.cs` | Temporary `tray-debug.log` appended unconditionally in release builds with no size limit, causing unbounded disk growth. | Restrict logging to `#if DEBUG` builds (and keep a 256 KB rotation/truncate guard). | Fixed |
| SEC-5 | Low | `Services/UpdateChecker.cs` | Instantiated a new `HttpClient` per update check call, risking socket exhaustion if invoked repeatedly. | Use a shared `static readonly HttpClient` with a 10-second timeout. | Fixed |
| SEC-6 | High | `App.xaml.cs` | Unpackaged portable exe P/Invoked Win32 system DLLs without restricting the DLL search path, risking DLL side-loading / hijacking (CWE-426/427) when run from user-writable folders. | Added `[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]`. | Fixed |
| SEC-7 | High | `Views/SettingsWindow.xaml.cs` | `ExportCsvButton_Click` launched relative `"explorer.exe"` with `UseShellExecute = true`. | Resolve full Windows directory path to `explorer.exe`, verify file existence, and use `UseShellExecute = false`. | Fixed |
| SEC-8 | Medium | `Services/UpdateChecker.cs` | `CheckAsync` read unbounded JSON body and did not check `Uri.Host`, `UserInfo`, default port, control chars, or redirect host. | Stream with `ResponseHeadersRead` capped at 256 KB; validate `api.github.com` host after redirects and strictly validate `github.com` URL components. | Fixed |
| SEC-9 | Medium | `App.xaml.cs` | `ActivateExistingInstance` posted `WM_RESTORE` to any window matching the title string (spoofing risk). | Verify target window's owning process executable path matches `Environment.ProcessPath`. | Fixed |
| SEC-10 | Medium | `Services/PerAppTracker.cs`, `Services/WifiService.cs` | Unbounded native buffer size passed to `AllocHGlobal` and unchecked `int` row counts/offsets in `iphlpapi`/`wlanapi` interop. | Cap TCP/UDP table buffers at 64 MB, bound `n` to `(size - 4) / stride`, use `long` offset math, and bound WLAN interface count to `1..256` with `IntPtr.Add(..., checked(...))`. | Fixed |
| SEC-11 | Medium | `Services/SettingsService.cs`, `Services/HistoryStore.cs` | Deserialized local JSON had no file-size cap and numeric settings were not clamped/checked for `NaN`/`Infinity` or negative byte counts. | Cap `settings.json` (1 MB) and `usage-history.json` (32 MB); sanitize and clamp all numeric settings on load. | Fixed |
| SEC-12 | Medium | `.github/workflows/build.yml`, `.github/workflows/release.yml` | Missing least-privilege `permissions: contents: read` in `build.yml`, missing `persist-credentials: false`, and inline `${{ ... }}` interpolation in `run:` scripts. | Added explicit `permissions: contents: read`, `persist-credentials: false` on both workflows, and moved interpolated values into `env:`. | Fixed |
| SEC-13 | Low | `Services/SettingsService.cs`, `Services/HistoryStore.cs` | Predictable `.tmp` filename without cleanup on failure. | Use unique GUID temp filenames and delete them in `catch` if `File.Move` fails. | Fixed |
| SEC-14 | Low | `Services/SettingsService.cs` | `RegistryKey` not disposed and no embedded-quote check on `Environment.ProcessPath`. | Dispose via `using var key` and reject executable paths containing `"`. | Fixed |
| SEC-15 | Low | `Views/SettingsWindow.xaml.cs` | Raw leading LF (`\n`) not guarded in CSV formula neutralization. | Check `value[0] == '\n'` in addition to trimmed leading trigger chars. | Fixed |

## Bugs Found & Fixed

| ID | Severity | Location | Root Cause | Fix | Status |
|---|---|---|---|---|---|
| BUG-1 | High | `Views/HudWindow.cs` | `_repositionTimer` (500 ms `DispatcherTimer`) was never stopped when `HudWindow` closed. Toggling the HUD off/on in Settings leaked zombie timers calling Win32 APIs and updating UI forever. | Hook `Closed += (_, _) => _repositionTimer.Stop();` in `HudWindow`'s constructor. | Fixed |
| BUG-2 | Medium | `MainWindow.xaml.cs` | `ShowSettings()` created a new `SettingsWindow` every time instead of bringing an existing instance to front (`SettingsWindow.BringToFront()` existed but was unused), leaking windows and overwriting `_settingsWin`. | Check `if (_settingsWin is not null) { _settingsWin.BringToFront(); return; }` in `ShowSettings()`. | Fixed |
| BUG-3 | Medium | `MainWindow.xaml.cs` | `OnSpeedChanged()` added `downDelta`/`upDelta` to `DailyDownloadBytes`/`DailyUploadBytes` *before* calling `_settings.ResetDailyIfNeeded()`. On midnight rollover, the new day's first tick delta was added and immediately wiped to 0. | Call `_settings.ResetDailyIfNeeded()` *before* accumulating `DailyDownloadBytes`/`DailyUploadBytes`. | Fixed |
| BUG-4 | Low | `MainWindow.xaml.cs` | `LatencyLoopAsync()` executed a redundant `await WifiService.PingAsync()` before entering the `while (true)` loop, causing two back-to-back ICMP pings at startup before querying WiFi or waiting. | Remove the redundant pre-loop ping so the first iteration measures both latency and WiFi association once. | Fixed |
| BUG-5 | Low | `Services/HistoryStore.cs` | `AddPerAppDelta()` computed an unused `key` variable via `DateTime.Now` and then called `DateTime.Now` a second time when invoking `AddDay()`, creating a minor midnight-straddle inconsistency and dead code. | Compute `DateOnly.FromDateTime(DateTime.Now)` once and remove the unused local string. | Fixed |
| BUG-6 | Low | `App.xaml.cs` | Single-instance `Mutex` was not cleaned up cleanly via `GC.KeepAlive` / disposal on exit (minor). | Documented; kept static for full process lifetime as required. | Fixed / Noted |
| BUG-7 | Medium | `Services/NetworkAdapterService.cs` | Starting in .NET 9+ (including .NET 11), `NetworkInterface.GetAllNetworkInterfaces()` passes `GAA_FLAG_INCLUDE_ALL_INTERFACES` on Windows, surfacing 20–80+ `NotPresent` phantom adapters (e.g., `Cellular 2..17`), NDIS filters, and tunnel pseudo-interfaces. | Skip `NotPresent`/`Unknown`/`LowerLayerDown`, hide `Wwanpp`/`Wwanpp2` (`Cellular`) unless `Up`, exclude `Tunnel` when virtual adapters are off, deduplicate by `Id`, and expand `IsVirtual()`. | Fixed |

## Performance Findings

| ID | Area | Location | Issue | Fix | Status |
|---|---|---|---|---|---|
| PERF-1 | GDI / Shell | `Services/TrayIconService.cs` | Every poll tick (up to 4 Hz if `PollIntervalMs = 250`) allocated a new `Bitmap`, `Font`, `SolidBrush`, and `HICON` and called `Shell_NotifyIcon(NIM_MODIFY)`, even if the formatted text was unchanged. | Throttle tray redraws to at most 1 Hz, skip GDI redraw when the formatted text is unchanged, and reuse cached `Font`/`SolidBrush` instances (disposed in `Dispose()`). | Fixed |
| PERF-2 | Memory / CPU | `Services/SpeedHistory.cs` | `Add()` called LINQ `.Average()` twice over the entire queue (up to 1,200 elements) on every tick — O(n) per sample. | Maintain running `_sumDownloadBps`/`_sumUploadBps` (subtract dequeued, add enqueued) for O(1) average calculation. | Fixed |
| PERF-3 | UI / XAML | `MainWindow.xaml.cs` | `DrawGraph()` allocated two new `LinearGradientBrush` objects and rebuilt all dashed gridline `Line` elements on every tick even when dimensions were unchanged. | Cache gradient brushes as fields and rebuild gridlines only when `(width, height)` changes. | Fixed |
| PERF-4 | UI / XAML | `MainWindow.xaml.cs` | `OnSpeedChanged()` allocated a new `SolidColorBrush` for `StatusDot.Fill` on every poll tick. | Cache online/offline brushes and only assign when connection state changes. | Fixed |
| PERF-5 | CPU | `MainWindow.xaml.cs` | `UpdateHistoryChart()` computed the 7-day moving average with `totals.Skip(...).Take(...).Average()` inside a loop — O(n × window). | Use an O(n) sliding window sum. | Fixed |
| PERF-6 | Win32 / DWM | `Views/HudWindow.cs` | `Reposition()` called `SetWindowLong(GWL_EXSTYLE, ...)` unconditionally every 500 ms, triggering unnecessary style updates. | Only call `SetWindowLong` when required style bits are missing. | Fixed |
| PERF-7 | Allocations | `App.xaml.cs` | `ActivateExistingInstance()` allocated a new `StringBuilder(256)` for every top-level window during `EnumWindows`. | Reuse a single `StringBuilder(256)` across the enumeration callback. | Fixed |
| PERF-8 | Allocations | `Services/PerAppTracker.cs` | `Snapshot()` constructed `new List<AppUsage>()` without initial capacity. | Pre-size `new List<AppUsage>(counts.Count)`. | Fixed |

## Dependency & Runtime Modernization

- Target framework: `net8.0-windows10.0.19041.0` → `net11.0-windows10.0.19041.0` (note: local dev machine currently has only `.NET 11.0.1` *runtime* and `.NET 8.0.412` SDK; .NET 11 SDK is required to build locally and is configured in CI).
- `Microsoft.WindowsAppSDK`: `1.7.250310001` → `2.7.2`
- `CommunityToolkit.Mvvm`: `8.2.2` → `8.4.2`
- `System.Drawing.Common`: `8.0.0` → `11.0.1`
- GitHub Actions: `actions/checkout@v5` → `actions/checkout@v7`, `actions/setup-dotnet@v6` (`dotnet-version: '11.0.x'`), `microsoft/setup-msbuild@v3`, `actions/upload-artifact@v7`, `softprops/action-gh-release@v3`.
