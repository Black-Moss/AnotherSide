namespace AnotherSide;

using AnotherSide.Models;
using AnotherSide.Services;

static class Program
{
    private static WindowSnapService? _snapService;
    private static SettingForm? _settingForm;

    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        
        // 加载设置
        var settings = SettingsService.Load();
        
        // 创建服务
        _snapService = new WindowSnapService(settings);
        
        // 如果设置了开机自启动，则自动开始监控
        if (settings.AutoStart)
        {
            _snapService.Start();
        }
        
        // 创建设置窗体
        _settingForm = new SettingForm();
        
        // 运行应用
        Application.Run(_settingForm);
    }
}
