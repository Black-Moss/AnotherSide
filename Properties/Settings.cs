namespace AnotherSide.Properties;

using System.Configuration;

/// <summary>
/// 应用程序设置
/// </summary>
public static class AppSettings
{
    private static Settings Default => Settings.Default;
    
    public static int SnapDistance
    {
        get => Default.SnapDistance;
        set => Default.SnapDistance = value;
    }
    
    public static int SnapDelay
    {
        get => Default.SnapDelay;
        set => Default.SnapDelay = value;
    }
    
    public static int CheckInterval
    {
        get => Default.CheckInterval;
        set => Default.CheckInterval = value;
    }
    
    public static bool AutoStart
    {
        get => Default.AutoStart;
        set => Default.AutoStart = value;
    }
    
    public static bool ShowAnimation
    {
        get => Default.ShowAnimation;
        set => Default.ShowAnimation = value;
    }
    
    public static bool MinimizeToTaskbar
    {
        get => Default.MinimizeToTaskbar;
        set => Default.MinimizeToTaskbar = value;
    }
    
    public static void Save()
    {
        Default.Save();
    }
}

/// <summary>
/// 设置类
/// </summary>
public sealed class Settings : ApplicationSettingsBase
{
    private static Settings? defaultInstance;
    
    public static Settings Default
    {
        get
        {
            if (defaultInstance == null)
            {
                defaultInstance = new Settings();
            }
            return defaultInstance;
        }
    }
    
    [UserScopedSetting]
    [DefaultSettingValue("20")]
    public int SnapDistance
    {
        get { return (int)this["SnapDistance"]; }
        set { this["SnapDistance"] = value; }
    }
    
    [UserScopedSetting]
    [DefaultSettingValue("500")]
    public int SnapDelay
    {
        get { return (int)this["SnapDelay"]; }
        set { this["SnapDelay"] = value; }
    }
    
    [UserScopedSetting]
    [DefaultSettingValue("50")]
    public int CheckInterval
    {
        get { return (int)this["CheckInterval"]; }
        set { this["CheckInterval"] = value; }
    }
    
    [UserScopedSetting]
    [DefaultSettingValue("false")]
    public bool AutoStart
    {
        get { return (bool)this["AutoStart"]; }
        set { this["AutoStart"] = value; }
    }
    
    [UserScopedSetting]
    [DefaultSettingValue("true")]
    public bool ShowAnimation
    {
        get { return (bool)this["ShowAnimation"]; }
        set { this["ShowAnimation"] = value; }
    }
    
    [UserScopedSetting]
    [DefaultSettingValue("true")]
    public bool MinimizeToTaskbar
    {
        get { return (bool)this["MinimizeToTaskbar"]; }
        set { this["MinimizeToTaskbar"] = value; }
    }
}
