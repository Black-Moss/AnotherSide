namespace AnotherSide.Services;

using System.Text.Json;
using AnotherSide.Models;

/// <summary>
/// 本地化服务 - JSON实现
/// </summary>
public class LocalizationService
{
    private static LocalizationService? _instance;
    public static LocalizationService Instance => _instance ??= new LocalizationService();
    
    private Dictionary<string, string> _strings = new();
    private string _currentCulture = "zh-CN";
    private readonly string _resourcesPath;
    
    public event Action? OnLanguageChanged;
    
    private LocalizationService()
    {
        _resourcesPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources");
        LoadLanguage("zh-CN");
    }
    
    /// <summary>
    /// 当前语言
    /// </summary>
    public string CurrentCulture => _currentCulture;
    
    /// <summary>
    /// 设置语言
    /// </summary>
    public void SetLanguage(string cultureName)
    {
        if (_currentCulture == cultureName) return;
        
        _currentCulture = cultureName;
        LoadLanguage(cultureName);
        OnLanguageChanged?.Invoke();
    }
    
    /// <summary>
    /// 加载语言文件
    /// </summary>
    private void LoadLanguage(string cultureName)
    {
        try
        {
            var path = Path.Combine(_resourcesPath, $"{cultureName}.json");
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                var loaded = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                if (loaded != null)
                {
                    _strings = loaded;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load language: {ex.Message}");
            _strings = new();
        }
    }
    
    /// <summary>
    /// 获取本地化字符串
    /// </summary>
    public string GetString(string key)
    {
        if (_strings.TryGetValue(key, out var value))
        {
            return value;
        }
        return key;
    }
    
    /// <summary>
    /// 获取本地化字符串（带格式化参数）
    /// </summary>
    public string GetString(string key, params object[] args)
    {
        var format = GetString(key);
        try
        {
            return string.Format(format, args);
        }
        catch
        {
            return format;
        }
    }
    
    /// <summary>
    /// 获取支持的语言列表
    /// </summary>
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
                    catch { }
                }
            }
        }
        catch { }
        
        return cultures;
    }
}

/// <summary>
/// 本地化扩展方法
/// </summary>
public static class LocalizationExtensions
{
    /// <summary>
    /// 获取本地化字符串
    /// </summary>
    public static string _(this string key)
    {
        return LocalizationService.Instance.GetString(key);
    }
    
    /// <summary>
    /// 获取本地化字符串（带格式化参数）
    /// </summary>
    public static string _(this string key, params object[] args)
    {
        return LocalizationService.Instance.GetString(key, args);
    }
}
