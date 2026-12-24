using CommunityToolkit.Mvvm.ComponentModel;

namespace Windows11NetworkMonitor.Models;

public sealed partial class AppSettings : ObservableObject
{
    [ObservableProperty]
    public partial string AdapterMode { get; set; } = "Auto"; // Auto | Combined | <adapterId>

    [ObservableProperty]
    public partial int PollIntervalMs { get; set; } = 1000;

    [ObservableProperty]
    public partial bool ShowTaskbarHud { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowGraph { get; set; } = true;

    [ObservableProperty]
    public partial bool IncludeVirtualAdapters { get; set; } = false;

    [ObservableProperty]
    public partial bool StartWithWindows { get; set; } = false;

    [ObservableProperty]
    public partial bool DarkMode { get; set; } = false;

    [ObservableProperty]
    public partial string ThemeMode { get; set; } = "System"; // System | Light | Dark

    [ObservableProperty]
    public partial int HistoryRetentionDays { get; set; } = 90;

    [ObservableProperty]
    public partial bool TrackPerApp { get; set; } = true;

    // Pause semantics: stop accumulating session/daily/history/per-app counters only.
    // Live speed display, graph, tray and HUD keep updating so the link stays visible.
    [ObservableProperty]
    public partial bool TrackingPaused { get; set; } = false;

    // Daily usage alert. 0 = disabled; the limit counts download + upload combined.
    [ObservableProperty]
    public partial double DailyLimitGB { get; set; } = 0;

    // Alert bookkeeping (persisted so restarts don't re-nag): highest threshold
    // announced (0 none, 1 = 90%, 2 = 100%) and the day it was announced for.
    [ObservableProperty]
    public partial int DailyAlertStage { get; set; }

    [ObservableProperty]
    public partial DateOnly DailyAlertDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);

    // HUD placement (relative / absolute offsets in DIPs)
    [ObservableProperty]
    public partial int HudOffsetX { get; set; } = 0;

    [ObservableProperty]
    public partial int HudOffsetY { get; set; } = 0;

    [ObservableProperty]
    public partial string HudDock { get; set; } = "Bottom"; // Bottom | Bottom-Left | Bottom-Center | Top | Top-Left | Top-Right | Left | Right

    // HUD appearance & customisations
    [ObservableProperty]
    public partial string HudFontFamily { get; set; } = "Segoe UI";

    [ObservableProperty]
    public partial double HudFontSize { get; set; } = 11;

    [ObservableProperty]
    public partial string HudFontWeight { get; set; } = "Normal"; // Normal | SemiBold | Bold

    [ObservableProperty]
    public partial string HudColorScheme { get; set; } = "Auto"; // Auto | CleanWhite | FrostWhite | ArcticWhite | PearlLight | WhiteCard | White | Cyan | Green | Amber | Violet | Custom

    [ObservableProperty]
    public partial string HudTextColor { get; set; } = ""; // Hex (e.g. #FFFFFF) or empty for theme/auto

    [ObservableProperty]
    public partial string HudDownColor { get; set; } = ""; // Hex for download speed (e.g. #38BDF8) or empty

    [ObservableProperty]
    public partial string HudUpColor { get; set; } = ""; // Hex for upload speed (e.g. #4ADE80) or empty

    [ObservableProperty]
    public partial string HudBgColor { get; set; } = ""; // Hex for background (e.g. #000000) or empty for auto

    [ObservableProperty]
    public partial double HudBgOpacity { get; set; } = 0.75; // 0.0 (transparent) to 1.0 (opaque)

    [ObservableProperty]
    public partial double HudCornerRadius { get; set; } = 6; // 0 to 20 DIPs

    [ObservableProperty]
    public partial bool HudShowBorder { get; set; } = false;

    [ObservableProperty]
    public partial string HudBorderColor { get; set; } = ""; // Hex or empty

    [ObservableProperty]
    public partial bool HudCompact { get; set; } = false; // Compact format: ↓12M ↑2M

    [ObservableProperty]
    public partial long SessionDownloadBytes { get; set; }

    [ObservableProperty]
    public partial long SessionUploadBytes { get; set; }

    [ObservableProperty]
    public partial long DailyDownloadBytes { get; set; }

    [ObservableProperty]
    public partial long DailyUploadBytes { get; set; }

    [ObservableProperty]
    public partial DateOnly DailyDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);

    public void ResetDailyIfNeeded()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (DailyDate != today)
        {
            DailyDate = today;
            DailyDownloadBytes = 0;
            DailyUploadBytes = 0;
        }
    }
}
