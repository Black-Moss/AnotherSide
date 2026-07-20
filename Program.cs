using AnotherSide.Helpers;
using AnotherSide.Services;

namespace AnotherSide;

internal static class Program
{
    private static WindowSnapService? _snapService;
    private static SettingForm? _settingForm;
    public const string Version = "1.0.0";

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // 加载箭头图片
        var arrowPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "arrow.png");
        if (File.Exists(arrowPath))
            ScreenArrowRenderer.LoadArrowImage(arrowPath);

        // 加载设置
        var settings = SettingsService.Load();

        // 创建服务
        _snapService = new WindowSnapService(settings);

        // 如果设置了开机自启动，则自动开始监控
        if (settings.AutoStart) _snapService.Start();

        // 创建设置窗体
        _settingForm = new SettingForm(_snapService);

        // 注册退出事件，确保程序退出时恢复被吸附的窗口
        Application.ApplicationExit += (_, _) => { _snapService?.RestoreSnappedWindows(); };

        // 运行应用
        Application.Run(_settingForm);
    }
}