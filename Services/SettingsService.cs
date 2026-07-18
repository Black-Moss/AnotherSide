namespace AnotherSide.Services;

using AnotherSide.Models;
using System.Text.Json;

/// <summary>
/// 设置管理服务
/// </summary>
public class SettingsService
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AnotherSide",
        "settings.json"
    );
    
    /// <summary>
    /// 加载设置
    /// </summary>
    public static SnapSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<SnapSettings>(json) ?? new SnapSettings();
            }
        }
        catch
        {
            // 加载失败时使用默认设置
        }
        
        return new SnapSettings();
    }
    
    /// <summary>
    /// 保存设置
    /// </summary>
    public static void Save(SnapSettings settings)
    {
        try
        {
            var directory = Path.GetDirectoryName(SettingsPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            
            var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // 保存失败时忽略
        }
    }
}
