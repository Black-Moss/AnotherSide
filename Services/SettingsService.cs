using System.Text.Json;
using AnotherSide.Models;

namespace AnotherSide.Services;

// 设置管理服务
public static class SettingsService
{
    private static readonly string SettingsPath = Path.Combine(
        AppContext.BaseDirectory,
        "settings.json"
    );

    private static readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    // 加载设置
    public static SnapSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<SnapSettings>(json, _options) ?? new SnapSettings();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsService] Load failed: {ex.Message}");
        }

        return new SnapSettings();
    }

    // 保存设置
    public static void Save(SnapSettings settings)
    {
        try
        {
            var directory = Path.GetDirectoryName(SettingsPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            var json = JsonSerializer.Serialize(settings, _options);
            File.WriteAllText(SettingsPath, json);
            System.Diagnostics.Debug.WriteLine($"[SettingsService] Saved to: {SettingsPath}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsService] Save failed: {ex.Message}\n{ex.StackTrace}");
        }
    }
}
