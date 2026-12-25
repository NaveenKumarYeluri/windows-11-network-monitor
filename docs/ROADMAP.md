# Roadmap

## Shipped
### v1.7.5 (via GitHub Releases — self-contained & framework-dependent zips)
- [x] Deep security hardening (SEC-6 through SEC-15):
      - Added assembly-level `DefaultDllImportSearchPaths(DllImportSearchPath.System32)` to prevent DLL side-loading/hijacking in portable installs
      - Resolved full system path to `explorer.exe` with `UseShellExecute = false` in CSV export
      - Hardened `UpdateChecker` with 256 KB response cap, redirect host validation (`api.github.com`), and strict URL checks (`github.com`, HTTPS, default port, no userinfo/control chars)
      - Verified owning executable path before posting `WM_RESTORE` in single-instance activation
      - Added buffer-size and row-count bounds checks to `PerAppTracker` and `WifiService` native interop
      - Added file-size caps and numeric sanitization on loaded `settings.json` and `usage-history.json`, unique GUID temp files with failure cleanup, `RegistryKey` disposal, and raw LF CSV guard
      - Hardened GitHub Actions workflows with `permissions: contents: read`, `persist-credentials: false`, and `env:` variable passing

### v1.7.4 (via GitHub Releases — self-contained & framework-dependent zips)
- [x] Filtered `Unknown`/`LowerLayerDown` and non-connected `Wwanpp`/`Wwanpp2` (`Cellular`) interfaces so phantom `Cellular 2..17` mobile broadband entries no longer clutter the Adapters list on `.NET 11` (connected cellular adapters still appear automatically).

### v1.7.3 (via GitHub Releases — self-contained & framework-dependent zips)
- [x] Added framework-dependent (`-framework-dependent.zip`) release asset using the installed `.NET 11` runtime (`SelfContained=false`, `WindowsAppSDKSelfContained=true`) alongside the self-contained zip.

### v1.7.2 (via GitHub Releases — folder zip)
- [x] Renamed HUD theme presets to Indian names (preserving internal `Tag` values for backwards compatibility with existing `settings.json`): Swetha, Himani, Neelgiri, Moti, Chandan, Raat, Mayura Cyan, Panna Green, Kesari Amber, and Jamuni Violet.

### v1.7.1 (via GitHub Releases — folder zip)
- [x] Filtered `OperationalStatus.NotPresent` phantom adapters, `NetworkInterfaceType.Tunnel` pseudo-interfaces, duplicate IDs, and NDIS/filter/WAN Miniport/debug/docker noise surfaced by `.NET 9+/11`'s `GAA_FLAG_INCLUDE_ALL_INTERFACES` behavior in `NetworkAdapterService.GetAdapters()` (fixes 20+ extra entries in the Adapters list on v1.7.0).

### v1.7.0 (via GitHub Releases — folder zip)
- [x] Platform & dependency modernization:
      - Upgraded target framework to **`.NET 11`** (`net11.0-windows10.0.19041.0`, `LangVersion: latest`)
      - Upgraded `Microsoft.WindowsAppSDK` to **`2.7.2`**, `CommunityToolkit.Mvvm` to **`8.4.2`**, and `System.Drawing.Common` to **`11.0.1`**
      - Migrated `AppSettings` `[ObservableProperty]` fields to AOT/WinRT-compatible `partial` properties (fixes all `MVVMTK0045` warnings)
      - Upgraded GitHub Actions workflows to `windows-2025` (VS 2026 / MSBuild 18) and `actions/checkout@v7`
- [x] Security hardening:
      - Validated GitHub Releases `html_url` (HTTPS + repo prefix) before `Process.Start`
      - Atomic temp-file + `File.Move` writes for `settings.json` and `usage-history.json`
      - Shared `static readonly HttpClient` in `UpdateChecker`
      - Guarded `TrayIconService.Log` behind `#if DEBUG` with a 256 KB cap
- [x] Bug fixes:
      - Fixed `HudWindow._repositionTimer` leak on close
      - Prevented duplicate `SettingsWindow` instances (`BringToFront()`)
      - Fixed midnight rollover ordering (`ResetDailyIfNeeded()` before adding deltas)
      - Removed redundant duplicate startup ICMP ping in `LatencyLoopAsync()`
      - Removed dead code and duplicate `DateTime.Now` call in `HistoryStore.AddPerAppDelta()`
- [x] Performance optimizations:
      - 1 Hz tray redraw throttle, skip-if-unchanged GDI cache, and reused `Font`/`SolidBrush`
      - O(1) running sums in `SpeedHistory`
      - Cached graph gradient brushes, gridlines, and status dot brushes; O(n) sliding-window moving average
      - Skipped redundant `SetWindowLong` calls in `HudWindow`, reused `StringBuilder` in `EnumWindows`, pre-sized `List<AppUsage>`
- [x] Added `AGENTS.md` and `docs/AUDIT_AND_BUGS.md` for AI assistants and contributors

### v1.6.1 (via GitHub Releases — folder zip)
- [x] HUD Transparency & Corner Radius Rendering:
      - Enabled native Desktop Acrylic backdrop (`DesktopAcrylicBackdrop` and DWM `DWMSBT_TRANSIENTWINDOW`) for the HUD window, allowing true glass-like transparency over the Windows 11 taskbar without black box bleed-through.
      - Implemented physical window clipping via Win32 `SetWindowRgn` (`CreateRoundRectRgn`), dynamically scaled to monitor DPI, eliminating rectangular black corner artifacts and rendering smooth pill / rounded corners against the desktop.
      - Removed hardcoded opacity overrides so user-specified background opacity (0–100%) is faithfully applied.
      - Fixed CI build failure (CS0029) by aligning composition backdrop interfaces with proper `Windows.UI.Composition` types.

### v1.6.0 (via GitHub Releases — folder zip)
- [x] HUD Customizations (Appearance & Placement):
      - Custom typography: expanded font family selection with 25+ system and monospace fonts (Segoe UI, Segoe UI Variable, Cascadia Code, Cascadia Mono, Consolas, Bahnschrift, Arial, Calibri, Verdana, Tahoma, Century Gothic, JetBrains Mono, Fira Code, or custom), font size (8–24 pt), and font weight (Normal, SemiBold, Bold)
      - Dynamic window sizing based on font size, DPI scaling, and format to ensure zero clipping
      - Expanded dock placement options: Bottom (Taskbar near tray clock), Bottom-Left, Bottom-Center, Top (Screen top center), Top-Left, Top-Right, Left, Right + horizontal and vertical offset fine-tuning (±1000 DIPs)
      - Color schemes & presets: Auto (Follows Theme/System), Clean White (Light Surface), Frost Glass (Translucent White), Arctic Minimal (White & Blue), Pearl (Zinc Light), White Card (Crisp White on Dark), Pure White Text, Cyberpunk Cyan, Matrix Green, Neon Amber, Electric Violet, and Custom
      - Independent download/upload speed colors, text color, and background color customization (hex codes)
      - Background opacity control (0% transparent floating text to 100% solid)
      - Corner radius adjustment (sharp 0px to smooth pill 20px) and subtle border styling
      - Compact speed format option (e.g. `↓12M ↑1.5M`)
      - Interactive live HUD preview card in Settings window with real-time updates and instant live application on Save
- [x] Auto-hide HUD overlay when foreground window is in fullscreen mode (gaming / presentation mode)
- [x] GitHub Actions workflow modernization: migrated all actions to native Node.js 24 runtime (`actions/checkout@v5`, `actions/setup-dotnet@v6`, `microsoft/setup-msbuild@v3`, `softprops/action-gh-release@v3`, `actions/upload-artifact@v7`), eliminating Node 20 deprecation and forced-runtime warnings.

### v1.5.1 (via GitHub Releases — folder zip)
- [x] Security & interop hardening:
      - Quoted executable path in Run registry key (CWE-428 mitigation)
      - Sanitized CSV formula trigger characters in data export (CWE-1236 mitigation)
      - Fixed native WiFi P/Invoke struct layouts (WLAN_CONNECTION_ATTRIBUTES, WLAN_ASSOCIATION_ATTRIBUTES, DOT11_SSID)
      - Fixed IPv6 TCP table stride and PID offset alignment
      - Released unmanaged OS process handles in PerAppTracker
      - Removed desktop-wide FindWindow call and tied HUD to its own window handle with proper DPI scaling
      - Synchronized HistoryStore across windows to preserve retention pruning
      - Graceful error handling for update checks

### v1.5.0 (via GitHub Releases — folder zip)
- [x] Fluent polish (UI modernization phase 3):
      Mica backdrop on the main window and the Settings window (page background
      made transparent so the desktop material shows through the semi-transparent
      cards; graceful no-op on pre-Win11)
- [x] Status chip row at the top of the dashboard: connection-state pill with a
      green/gray dot (Online - WiFi/Ethernet/adapter or No active adapter),
      a WiFi SSID + signal pill when associated, and a "Tracking paused" pill
      while tracking is paused
- [x] One-shot 300 ms fade-in of the dashboard content on launch (entrance
      animation without per-tick churn)

### v1.4.0 (via GitHub Releases — folder zip)
- [x] Statistics & trends (UI modernization phase 2):
      history chart + daily-totals list now follow a 7 / 30 / 90-day range selector
- [x] 7-day moving-average trend line drawn over the daily bars (full windows
      only, dashed green, hover tooltip)
- [x] Tap a bar to open that day's per-app breakdown (estimated attribution,
      top 8 apps) with a hide control and a purple highlight on the selected bar
- [x] Trend cards: this week vs last week and month-to-date vs the same span
      last month (byte totals + % delta with up/down arrows), projected
      month-end at the current pace, best day + daily average for the range
- [x] Weekly totals (last 12 Monday-start weeks) and monthly totals (last 12
      calendar months) lists under the daily totals
- [x] Bar width capped at 26px so 90-day ranges stay readable

### v1.3.0 (via GitHub Releases — folder zip)
- [x] Live graph revamp (UI modernization phase 1):
      time-range selector (1 min / 5 min / 15 min) with the speed-history buffer
      resized to hold up to 15 minutes of samples (clamped 60-1200 by poll interval)
- [x] Smooth Catmull-Rom spline rendering (cubic bezier PathGeometry) with
      gradient-filled areas under both series; nice-tick Y auto-scaling
      (1 / 2.5 / 5 x 10^k ceilings with 15% headroom)
- [x] Hover crosshair UI: dashed vertical line + download/upload marker dots +
      a tooltip card showing the exact time and speeds at the hovered sample
      (flips to the left near the right edge); grid rebuilt on reflow
- [x] Dashboard graph card restyled (title row with inline range selector,
      taller 220px canvas, legend kept)

### v1.1.0 (via GitHub Releases — folder zip)
- [x] Export history to CSV (Settings → writes device + per-app daily totals to
      `%LOCALAPPDATA%\...\exports\*.csv`, UTF-8 BOM, opens the folder in Explorer)
- [x] HUD dock UI (Settings: Bottom/Top/Left/Right side + ±500 DIP offsets, applied
      live on Save). Bottom auto-reserves the measured TrayNotifyWnd width so the
      clock and ^ overflow chevron are never covered; Top/Left/Right dock to
      screen edges (Top = top edge centered, Left/Right = mid-height screen sides)
- [x] Tray right-click menu (native TrackPopupMenu): Open dashboard / ⏸ Pause
      tracking / Check for updates / Settings / Exit, with a dynamic Pause ⇄ Resume
      label
- [x] Pause tracking — stops session/daily/history/per-app accumulation only;
      live speed, graph, tray and HUD keep updating (HUD shows ⏸); state persisted
      in settings.json
- [x] Check for updates — single unauthenticated GitHub Releases API call
      (startup + tray menu), tray balloon on newer tag, balloon click opens the
      release page; UpdateChecker compares tag vs assembly version
- [x] Daily usage alerts — Settings cap in GB (0 = off), tray balloon at 90% and
      100% of the limit (download + upload combined); alert stage persisted per
      day so restarts never re-warn the same crossing; balloon click → dashboard
- [x] 30-day history chart — stacked daily bars (blue download, orange upload)
      with bytes Y-axis + hover tooltips, repaint on totals change / reflow
- [x] WiFi SSID + signal % — wlanapi.dll WlanQueryInterface CURRENT_CONNECTION
      (DOT11_SSID + wlanSignalQuality), refreshed on the latency cadence,
      shown in the dashboard; hidden when not associated / wired-only
- [x] Bug fix: Settings no longer scrolls to top after Save (programmatic focus
      on the top ComboBox scrolled the page; focus move removed + offset restored)

## Shipped
### v1.2.3 (via GitHub Releases — folder zip)
- [x] Fix v1.2.2 ordering bug - NIM_SETVERSION was sent BEFORE NIM_ADD (only valid
      after a successful add; sent first it poisons the registration)
- [x] Initial icon uses the app's real NetworkMonitor.ico - SystemIcons.Application.Handle
      proved invalid in .NET 8 (NIM_MODIFY with it fails E_FAIL), which could poison
      the freshly added icon
- [x] Drawn speed-text icons kept in a 3-slot ring - Explorer references the previous
      HICON asynchronously; destroying it in the same tick can break the next modify
- [x] Failure-only diagnostics to %LOCALAPPDATA%\Windows11NetworkMonitor\tray-debug.log
      (Show failures, Rebind, TaskbarCreated, modify failures - no steady-state writes)
- [x] Investigation note: this test machine's shell currently does not render NEW
      non-elevated tray icons at all (verified with an independent pure-Win32 repro -
      Shell_NotifyIcon succeeds but no icon appears anywhere, and subsequent operations
      fail E_FAIL). The app follows the documented API contract and self-heals every
      tick; a machine reboot is the remaining remedy if the icon stays invisible

### v1.2.2 (via GitHub Releases — folder zip)
- [x] Tray icon root-cause fix for "icon gone after close" - the tray icon was
      gated on a stale `ShowTrayIcon: false` in settings.json (left over from the
      pre-v1.0.1 Settings checkbox that was later removed, leaving no way to
      re-enable it). The icon is now ALWAYS on: it is the app's exit path and
      restore anchor; the dead setting is removed
- [x] Self-healing tray icon - `Shell_NotifyIcon(NIM_MODIFY)` failures now
      re-register the icon instead of fading away silently; `NIM_ADD` success
      is tracked honestly; the icon can rebind to a new HWND if WinUI re-homes
      the main window (rebind deletes the stale registration first)
- [x] Second-launch restore fixed - `FindWindow` cannot see WinUI 3 windows
      (returns 0 even for an exact title match), so `ActivateExistingInstance`
      silently did nothing. It now enumerates windows and posts `WM_RESTORE`,
      which the running instance handles via `ShowFromTray`. Verified
      programmatically: close → second launch → window visible again

### v1.2.1 (via GitHub Releases — folder zip)
- [x] Close-to-tray made unconditional — the v1.2.0 Settings toggle made X exit
      when deselected (confusing: app + HUD closed). The toggle is removed;
      closing the window ALWAYS hides to tray and keeps monitoring; exit is the
      tray menu's Exit. Verified programmatically (WM_CLOSE → process alive,
      window hidden)

### v1.2.0 (via GitHub Releases — folder zip)
- [x] Run in tray / background — close (X) hides the window and keeps monitoring;
      one-time "Still running" balloon; reliable restore from tray click / HUD tap /
      second launch (AppWindow.Show + ShowWindow restore + foreground)
- [x] Periodic counter persistence — session/daily counters flushed ~once/minute
      (cadence from poll interval) with thread-safe settings writes, so hard
      kills lose < 1 min of counts instead of everything since launch
- [x] HUD focus-steal fix — the half-second topmost re-assertion in
      `HudWindow.Reposition()` now passes `SWP_NOACTIVATE`; without it the call
      could activate the HUD and steal focus from the active app (observed as
      focus jumping while clicking "New" in Snipping Tool mid-snip)
- [x] Screenshots shipped in README (`docs/screenshots/`, reviewed for PII - none)

### v1.0.1 (first public release — folder zip via GitHub Releases)
- [x] WinUI 3 scaffold, solution, GitHub Actions build (folder publish) + release packaging
- [x] NetworkAdapterService auto-detect (WiFi/Ethernet/any, Auto + Combined, live interval changes)
- [x] SpeedHistory + Canvas graph (~60 s window derived from poll interval, `B/s → GB/s` Y-axis, gridlines)
- [x] Tray icon with drawn speed text, click → dashboard / right-click → Settings (WndProc subclass),
      resilient to Explorer restarts, GDI-icon handles correctly freed
- [x] Taskbar HUD (bottom-docked over taskbar, nearest-monitor, DPI-scaled offsets, TOPMOST)
- [x] Settings (JSON) + start-with-Windows + Theme System/Light/Dark
- [x] Single-instance guard (second launch focuses the running window)
- [x] Session/daily counters + history persisted on every exit (no more lost "Today" data)
- [x] History: 7-day daily totals + per-app totals, retention `0–365 days` (pruned)
- [x] Per-app live list (TCP + UDP owner PIDs, IPv4 + IPv6, cached PID names) — estimated by connection share
- [x] App icon (ICO + PNG + SVG) and README acknowledgements / AI-build note

### v1.0.0 (internal build)
- [x] Initial feature freeze (see git history)

## Next
- [ ] Screenshots under `docs/screenshots/`
- [ ] LiveChartsCore graph (zoom, tooltips, fill)
- [ ] Native `GetIfTable2` path (64-bit counters, link speed)
- [ ] MSIX package + signing for Store
- [ ] Byte-accurate per-process traffic (WFP callout, admin)
- [ ] Installer (WiX / msix installer) + auto-update via Releases
- [ ] Localization (en-US, hi-IN first)
- [ ] Installer (WiX / msix installer) + auto-update via Releases
- [ ] Localization (en-US, hi-IN first)
