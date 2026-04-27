using System;
using System.IO;
using System.Text.Json;
using YwOverlay.Models;

namespace YwOverlay.Services;

public sealed class SettingsService
{
    private static readonly string s_dir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "yw-overlay");
    private static readonly string s_path = Path.Combine(s_dir, "settings.json");

    public AppSettings Settings { get; private set; } = new();

    public event Action? SettingsChanged;

    public void Load()
    {
        try
        {
            if (File.Exists(s_path))
            {
                var json = File.ReadAllText(s_path);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json);
                if (loaded != null) Settings = loaded;
            }
        }
        catch
        {
            Settings = new AppSettings();
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(s_dir);
            var json = JsonSerializer.Serialize(Settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(s_path, json);
            SettingsChanged?.Invoke();
        }
        catch
        {
        }
    }
}
