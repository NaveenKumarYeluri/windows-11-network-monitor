using System.Text.Json;
using Windows11NetworkMonitor.Models;

namespace Windows11NetworkMonitor.Services;

public sealed class SettingsService
{
    private static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Windows11NetworkMonitor");
    private static readonly string SettingsPath = Path.Combine(Dir, "settings.json");
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public AppSettings Load()
    {
        try
        {
            if (!System.IO.File.Exists(SettingsPath)) return new AppSettings();
            var json = System.IO.File.ReadAllText(SettingsPath);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOpts) ?? new AppSettings();
            loaded.ResetDailyIfNeeded();
            return loaded;
        }
        catch
        {
            return new AppSettings();
        }
    }

    // File writes from UI thread (toggles/alerts) and from the poll loop
    // (periodic counter persistence) must not interleave.
    private static readonly object SaveLock = new();

    public void Save(AppSettings settings)
    {
        lock (SaveLock)
        {
            Directory.CreateDirectory(Dir);
            var tmpPath = SettingsPath + ".tmp";
            System.IO.File.WriteAllText(tmpPath, JsonSerializer.Serialize(settings, JsonOpts));
            System.IO.File.Move(tmpPath, SettingsPath, overwrite: true);
        }
    }

    public void ApplyStartWithWindows(bool enable)
    {
        var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
        if (key is null) return;
        if (enable)
        {
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe))
                key.SetValue("Windows11NetworkMonitor", $"\"{exe}\"");
        }
        else
            key.DeleteValue("Windows11NetworkMonitor", false);
    }

    public static string SettingsFilePath => SettingsPath;
}
