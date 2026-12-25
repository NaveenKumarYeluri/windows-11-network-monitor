using System.Text.Json;
using Windows11NetworkMonitor.Models;

namespace Windows11NetworkMonitor.Services;

public sealed class SettingsService
{
    private const long MaxSettingsFileBytes = 1024 * 1024; // 1 MB
    private static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Windows11NetworkMonitor");
    private static readonly string SettingsPath = Path.Combine(Dir, "settings.json");
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public AppSettings Load()
    {
        try
        {
            if (!System.IO.File.Exists(SettingsPath)) return new AppSettings();
            var info = new FileInfo(SettingsPath);
            if (info.Length > MaxSettingsFileBytes) return new AppSettings();
            var json = System.IO.File.ReadAllText(SettingsPath);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOpts) ?? new AppSettings();
            Sanitize(loaded);
            loaded.ResetDailyIfNeeded();
            return loaded;
        }
        catch
        {
            return new AppSettings();
        }
    }

    private static void Sanitize(AppSettings s)
    {
        s.PollIntervalMs = Math.Clamp(s.PollIntervalMs, 250, 5000);
        s.HistoryRetentionDays = Math.Clamp(s.HistoryRetentionDays, 0, 365);
        s.DailyLimitGB = double.IsFinite(s.DailyLimitGB) ? Math.Clamp(s.DailyLimitGB, 0, 9999) : 0;
        s.DailyAlertStage = Math.Clamp(s.DailyAlertStage, 0, 2);
        s.HudOffsetX = Math.Clamp(s.HudOffsetX, -1000, 1000);
        s.HudOffsetY = Math.Clamp(s.HudOffsetY, -1000, 1000);
        s.HudFontSize = double.IsFinite(s.HudFontSize) ? Math.Clamp(s.HudFontSize, 8, 24) : 11;
        s.HudBgOpacity = double.IsFinite(s.HudBgOpacity) ? Math.Clamp(s.HudBgOpacity, 0.0, 1.0) : 0.75;
        s.HudCornerRadius = double.IsFinite(s.HudCornerRadius) ? Math.Clamp(s.HudCornerRadius, 0, 20) : 6;
        s.SessionDownloadBytes = Math.Max(0, s.SessionDownloadBytes);
        s.SessionUploadBytes = Math.Max(0, s.SessionUploadBytes);
        s.DailyDownloadBytes = Math.Max(0, s.DailyDownloadBytes);
        s.DailyUploadBytes = Math.Max(0, s.DailyUploadBytes);
    }

    // File writes from UI thread (toggles/alerts) and from the poll loop
    // (periodic counter persistence) must not interleave.
    private static readonly object SaveLock = new();

    public void Save(AppSettings settings)
    {
        lock (SaveLock)
        {
            Directory.CreateDirectory(Dir);
            var tmpPath = Path.Combine(Dir, $".settings-{Guid.NewGuid():N}.tmp");
            try
            {
                System.IO.File.WriteAllText(tmpPath, JsonSerializer.Serialize(settings, JsonOpts));
                System.IO.File.Move(tmpPath, SettingsPath, overwrite: true);
            }
            catch
            {
                try { if (System.IO.File.Exists(tmpPath)) System.IO.File.Delete(tmpPath); } catch { }
                throw;
            }
        }
    }

    public void ApplyStartWithWindows(bool enable)
    {
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
        if (key is null) return;
        if (enable)
        {
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe) && !exe.Contains('"'))
                key.SetValue("Windows11NetworkMonitor", $"\"{exe}\"");
        }
        else
            key.DeleteValue("Windows11NetworkMonitor", false);
    }

    public static string SettingsFilePath => SettingsPath;
}
