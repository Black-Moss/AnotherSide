using AnotherSide.Helpers;
using AnotherSide.Services;

namespace AnotherSide;

internal static class Program
{
    private static WindowSnapService? _snapService;
    private static SettingForm? _settingForm;
    public const string Version = "1.0.0";

    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // 守护进程模式：检查主进程状态并在异常退出时恢复窗口
        if (args.Length > 0 && args[0] == "--watchdog")
        {
            WatchdogHelper.RunWatchdog();
            return;
        }

        // 正常启动模式
        // 加载设置
        var settings = SettingsService.Load();

        // 根据设置加载箭头图片
        ScreenArrowRenderer.LoadSettings(settings.Custom.Arrow);

        // 创建服务
        _snapService = new WindowSnapService(settings);

        // 创建设置窗体（构造函数中会根据 AutoMonitorOnStart 自动启动监控）
        _settingForm = new SettingForm(_snapService);

        // 注册退出事件，确保程序退出时恢复被吸附的窗口
        Application.ApplicationExit += (_, _) =>
        {
            _snapService?.RestoreSnappedWindows();
            WatchdogHelper.StopWatchdog();
            WatchdogHelper.CleanupFiles();
        };

        // 启动时不显示设置窗口，直接最小化到托盘
        if (settings.Base.HideSettingsOnStart)
            _settingForm.WindowState = FormWindowState.Minimized;

        // 运行应用
        Application.Run(_settingForm);
    }
}
