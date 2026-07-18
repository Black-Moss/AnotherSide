namespace AnotherSide;

using AnotherSide.Models;
using AnotherSide.Services;

/// <summary>
/// 设置界面
/// </summary>
public partial class SettingForm : Form
{
    private WindowSnapService _snapService;
    private NotifyIcon _notifyIcon;
    private ContextMenuStrip _contextMenu;
    private StatusStrip _statusStrip;
    private ToolStripStatusLabel _statusLabel;
    private PropertyGrid _propertyGrid;
    private TableLayoutPanel _mainPanel;
    private FlowLayoutPanel _buttonPanel;
    private ComboBox _languageCombo;
    private FlowLayoutPanel _languagePanel;
    private Label _languageLabel;
    
    private SnapSettings _settings = new();
    
    public SettingForm()
    {
        InitializeComponent();
        InitializeCustomComponents();
        LoadSettings();
        
        // 订阅语言变更事件
        LocalizationService.Instance.OnLanguageChanged += OnLanguageChanged;
    }
    
    private void InitializeCustomComponents()
    {
        // 设置窗体属性
        Size = new Size(650, 550);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = true;
        MaximizeBox = false;
        
        // 创建布局
        _mainPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 4,
            ColumnCount = 1
        };
        _mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 60F));
        _mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 15F));
        _mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 15F));
        _mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 25F));
        
        // 设置属性网格
        _propertyGrid = new PropertyGrid
        {
            Dock = DockStyle.Fill,
            SelectedObject = _settings,
            PropertySort = PropertySort.Categorized,
            HelpVisible = true,
            ToolbarVisible = true
        };
        
        // 语言选择面板
        _languagePanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(10)
        };
        
        _languageLabel = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        
        _languageCombo = new ComboBox
        {
            Width = 150,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        LoadLanguages();
        _languageCombo.SelectedIndexChanged += LanguageCombo_SelectedIndexChanged;
        
        _languagePanel.Controls.Add(_languageLabel);
        _languagePanel.Controls.Add(_languageCombo);
        
        // 按钮面板
        _buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(10)
        };
        
        var btnCancel = new Button { Size = new Size(80, 30), DialogResult = DialogResult.Cancel };
        btnCancel.Click += (s, e) => Close();
        
        var btnOK = new Button { Size = new Size(80, 30), DialogResult = DialogResult.OK };
        btnOK.Click += BtnOK_Click;
        
        var btnApply = new Button { Size = new Size(80, 30) };
        btnApply.Click += BtnApply_Click;
        
        var btnStart = new Button { Size = new Size(100, 30), Name = "btnStart" };
        btnStart.Click += BtnStart_Click;
        
        var btnStop = new Button { Size = new Size(100, 30), Enabled = false, Name = "btnStop" };
        btnStop.Click += BtnStop_Click;
        
        var btnRecord = new Button { Size = new Size(100, 30), Name = "btnRecord" };
        btnRecord.Click += BtnRecord_Click;
        
        var btnRestore = new Button { Size = new Size(100, 30), Name = "btnRestore" };
        btnRestore.Click += BtnRestore_Click;
        
        _buttonPanel.Controls.AddRange(new Control[] { btnCancel, btnOK, btnApply, btnRestore, btnRecord, btnStop, btnStart });
        
        // 状态栏
        _statusStrip = new StatusStrip();
        _statusLabel = new ToolStripStatusLabel();
        _statusStrip.Items.Add(_statusLabel);
        
        _mainPanel.Controls.Add(_propertyGrid, 0, 0);
        _mainPanel.Controls.Add(_languagePanel, 0, 1);
        _mainPanel.Controls.Add(_buttonPanel, 0, 2);
        _mainPanel.Controls.Add(_statusStrip, 0, 3);
        
        Controls.Add(_mainPanel);
        
        // 初始化系统托盘
        InitializeNotifyIcon();
        
        // 初始化服务
        _snapService = new WindowSnapService(_settings);
        _snapService.OnStatusChanged += msg =>
        {
            if (InvokeRequired)
                Invoke(new Action(() => _statusLabel.Text = msg));
            else
                _statusLabel.Text = msg;
        };
        
        // 初始化界面语言
        UpdateUILanguage();
    }
    
    private void LoadLanguages()
    {
        _languageCombo.Items.Clear();
        foreach (var culture in LocalizationService.Instance.GetSupportedCultures())
        {
            _languageCombo.Items.Add(culture.DisplayName);
        }
        
        // 设置当前语言选中项
        var current = LocalizationService.Instance.CurrentCulture;
        for (int i = 0; i < _languageCombo.Items.Count; i++)
        {
            if (_languageCombo.Items[i].ToString() == GetDisplayName(current))
            {
                _languageCombo.SelectedIndex = i;
                break;
            }
        }
    }
    
    private string GetDisplayName(string code)
    {
        return code switch
        {
            "zh-CN" => "简体中文",
            "en-US" => "English",
            _ => code
        };
    }
    
    private void LanguageCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        var cultures = LocalizationService.Instance.GetSupportedCultures();
        if (_languageCombo.SelectedIndex >= 0 && _languageCombo.SelectedIndex < cultures.Count)
        {
            LocalizationService.Instance.SetLanguage(cultures[_languageCombo.SelectedIndex].Code);
        }
    }
    
    private void OnLanguageChanged()
    {
        if (InvokeRequired)
        {
            Invoke(new Action(UpdateUILanguage));
        }
        else
        {
            UpdateUILanguage();
        }
    }
    
    private void UpdateUILanguage()
    {
        var loc = LocalizationService.Instance;
        
        // 窗体标题
        Text = $"{loc.GetString("AppTitle")} - {loc.GetString("Settings")}";
        
        // 语言标签
        _languageLabel.Text = loc.GetString("Language") + ":";
        
        // 按钮文本
        foreach (Control ctrl in _buttonPanel.Controls)
        {
            if (ctrl is Button btn)
            {
                btn.Text = btn.Name switch
                {
                    "btnStart" => loc.GetString("StartMonitoring"),
                    "btnStop" => loc.GetString("StopMonitoring"),
                    "btnRecord" => loc.GetString("RecordLayout"),
                    "btnRestore" => loc.GetString("RestoreLayout"),
                    _ => btn.Text
                };
            }
        }
        
        // 取消和确定按钮
        foreach (Control ctrl in _buttonPanel.Controls)
        {
            if (ctrl is Button btn)
            {
                if (btn.DialogResult == DialogResult.Cancel)
                    btn.Text = loc.GetString("Cancel");
                if (btn.DialogResult == DialogResult.OK)
                    btn.Text = loc.GetString("OK");
            }
        }
        
        // 应用按钮
        foreach (Control ctrl in _buttonPanel.Controls)
        {
            if (ctrl is Button btn && btn.Name == string.Empty && btn.Text == "应用")
            {
                btn.Text = loc.GetString("Apply");
            }
        }
        
        // 托盘菜单
        if (_contextMenu != null)
        {
            _contextMenu.Items[0].Text = loc.GetString("ShowSettings");
            _contextMenu.Items[1].Text = loc.GetString("StartMonitoring");
            _contextMenu.Items[2].Text = loc.GetString("StopMonitoring");
            _contextMenu.Items[4].Text = loc.GetString("Exit");
        }
        
        _notifyIcon.Text = loc.GetString("AppTitle");
        
        // 刷新属性网格
        _propertyGrid.Refresh();
    }
    
    private void InitializeNotifyIcon()
    {
        var loc = LocalizationService.Instance;
        
        _contextMenu = new ContextMenuStrip();
        _contextMenu.Items.Add(loc.GetString("ShowSettings"), null, (s, e) => ShowFromTray());
        _contextMenu.Items.Add(loc.GetString("StartMonitoring"), null, (s, e) => StartMonitoring());
        _contextMenu.Items.Add(loc.GetString("StopMonitoring"), null, (s, e) => StopMonitoring());
        _contextMenu.Items.Add(new ToolStripSeparator());
        _contextMenu.Items.Add(loc.GetString("Exit"), null, (s, e) => ExitApplication());
        
        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = loc.GetString("AppTitle"),
            Visible = true,
            ContextMenuStrip = _contextMenu
        };
        
        _notifyIcon.DoubleClick += (s, e) => ShowFromTray();
    }
    
    private void LoadSettings()
    {
        _settings = SettingsService.Load();
        _propertyGrid.SelectedObject = _settings;
    }
    
    private void BtnOK_Click(object? sender, EventArgs e)
    {
        SaveSettings();
        Close();
    }
    
    private void BtnApply_Click(object? sender, EventArgs e)
    {
        SaveSettings();
    }
    
    private void BtnStart_Click(object? sender, EventArgs e)
    {
        StartMonitoring();
    }
    
    private void BtnStop_Click(object? sender, EventArgs e)
    {
        StopMonitoring();
    }
    
    private void BtnRecord_Click(object? sender, EventArgs e)
    {
        _snapService.RecordAllWindowLayouts();
    }
    
    private void BtnRestore_Click(object? sender, EventArgs e)
    {
        _snapService.RestoreAllWindows();
    }
    
    private void StartMonitoring()
    {
        _snapService.Start();
        _statusLabel.Text = LocalizationService.Instance.GetString("MonitoringStarted");
        UpdateButtonStates();
    }
    
    private void StopMonitoring()
    {
        _snapService.Stop();
        _statusLabel.Text = LocalizationService.Instance.GetString("MonitoringStopped");
        UpdateButtonStates();
    }
    
    private void UpdateButtonStates()
    {
        foreach (Control ctrl in _buttonPanel.Controls)
        {
            if (ctrl is Button btn)
            {
                if (btn.Name == "btnStart")
                    btn.Enabled = !_snapService.IsRunning;
                if (btn.Name == "btnStop")
                    btn.Enabled = _snapService.IsRunning;
            }
        }
    }
    
    private void SaveSettings()
    {
        _snapService.UpdateSettings(_settings);
        SettingsService.Save(_settings);
    }
    
    private void ShowFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }
    
    private void ExitApplication()
    {
        _snapService.Stop();
        _notifyIcon.Dispose();
        Application.Exit();
    }
    
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        
        if (WindowState == FormWindowState.Minimized)
        {
            Hide();
        }
    }
    
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            WindowState = FormWindowState.Minimized;
            Hide();
        }
        
        base.OnFormClosing(e);
    }
    
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            LocalizationService.Instance.OnLanguageChanged -= OnLanguageChanged;
        }
        base.Dispose(disposing);
    }
}
