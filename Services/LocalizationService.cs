using System.Diagnostics;
using System.Text.Json;
using AnotherSide.Models;

namespace AnotherSide.Services;

// 本地化服务 - JSON实现
public class LocalizationService
{
    private static LocalizationService? _instance;
    private readonly string _resourcesPath;

    private Dictionary<string, string> _strings = new();

    private LocalizationService()
    {
        _resourcesPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources");
        LoadLanguage("zh-CN");
    }

    public static LocalizationService Instance => _instance ??= new LocalizationService();

    // 当前语言
    public string CurrentCulture { get; private set; } = "zh-CN";

    public event Action? OnLanguageChanged;

    // 设置语言
    public void SetLanguage(string cultureName)
    {
        if (CurrentCulture == cultureName) return;

        CurrentCulture = cultureName;
        LoadLanguage(cultureName);
        OnLanguageChanged?.Invoke();
    }

    // 加载语言文件
    private void LoadLanguage(string cultureName)
    {
        try
        {
            var path = Path.Combine(_resourcesPath, $"{cultureName}.json");
            if (!File.Exists(path)) return;
            var json = File.ReadAllText(path);
            var loaded = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            if (loaded != null) _strings = loaded;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to load language: {ex.Message}");
            _strings = new Dictionary<string, string>();
        }
    }

    // 获取本地化字符串
    public string GetString(string key, params object[]? args)
    {
        var format = _strings.GetValueOrDefault(key, key);
        if (args == null) return format;
        try
        {
            return string.Format(format, args);
        }
        catch
        {
            return format;
        }
    }

    // 获取支持的语言列表
    public List<LanguageInfo> GetSupportedCultures()
    {
        var cultures = new List<LanguageInfo>();

        try
        {
            if (Directory.Exists(_resourcesPath))
            {
                var files = Directory.GetFiles(_resourcesPath, "*.json");
                foreach (var file in files)
                {
                    var name = Path.GetFileNameWithoutExtension(file);
                    try
                    {
                        cultures.Add(new LanguageInfo(name));
                    }
                    catch
                    {
                        // ignored
                    }
                }
            }
        }
        catch
        {
            // ignored
        }

        return cultures;
    }
}