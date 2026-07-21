using Microsoft.Win32;

namespace AnotherSide.Helpers;

/// <summary>
///     开机自启动管理（通过 Windows 注册表实现）
///     使用 HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run
/// </summary>
public static class AutoStartHelper
{
    private const string RegKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "AnotherSide";

    /// <summary>
    ///     获取当前自启动状态
    /// </summary>
    public static bool IsAutoStartEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegKeyPath, false);
            return key?.GetValue(AppName) != null;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    ///     设置开机自启动
    /// </summary>
    /// <param name="enabled">是否启用</param>
    /// <returns>操作是否成功</returns>
    public static bool SetAutoStart(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegKeyPath, true);
            if (key == null) return false;

            if (enabled)
            {
                // 获取当前可执行文件路径
                var exePath = Environment.ProcessPath;
                if (string.IsNullOrEmpty(exePath)) return false;

                // 使用引号包裹路径，防止路径含空格时出错
                key.SetValue(AppName, $"\"{exePath}\"");
            }
            else
            {
                key.DeleteValue(AppName, false);
            }

            return true;
        }
        catch
        {
            return false;
        }
    }
}