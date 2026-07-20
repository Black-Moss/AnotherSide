using AnotherSide.Helpers;
using AnotherSide.Models;
using AnotherSide.Services;

namespace AnotherSide;

// 设置界面 - 使用 TabControl 分页
public partial class SettingForm : Form
{
    private readonly ScreenArrowRenderer _arrowRenderer;
    private readonly WindowSnapService _snapService;
    private NotifyIcon _notifyIcon;
    private ContextMenuStrip _contextMenu;

    // 基本设置控件
    private NumericUpDown _numSnapDistance;
    private NumericUpDown _numCheckInterval;
    private NumericUpDown _numPopupThreshold;
    private CheckBox _chkAutoStart;
    private CheckBox _chkShowArrow;
    private CheckBox _chkRestoreOnExit;

    // 显示参数控件
    private NumericUpDown _numAnimationDuration;
    private NumericUpDown _numSnapBackCooldown;
    private CheckBox _chkUseHide;

    // 边缘设置控件
    private CheckBox _chkLeft, _chkRight, _chkTop, _chkBottom;
    private CheckBox _chkTopLeft, _chkTopRight, _chkBottomLeft, _chkBottomRight;

    // 语言
    private ComboBox _languageCombo;

    // 标签控件（用于本地化更新）
    private Label _lblSnapDistance, _lblCheckInterval, _lblPopupThreshold;
    private Label _lblAnimationDuration, _lblSnapBackCooldown, _lblUseHide;
    private Label _lblLanguage;
    private Button _btnStart, _btnStop, _btnRecord, _btnRestore;
    private Button _btnCancel, _btnOK, _btnApply;
    private ToolStripStatusLabel _statusLabel;
    private TabControl _tabControl;
    private TabPage _tabGeneral, _tabEdges, _tabDisplay, _tabAbout;

    private SnapSettings _settings = new();

    public SettingForm(WindowSnapService snapService)
    {
        _snapService = snapService;
        _notifyIcon = new NotifyIcon();
        _contextMenu = new ContextMenuStrip();
        _numSnapDistance = new NumericUpDown();
        _numCheckInterval = new NumericUpDown();
        _numPopupThreshold = new NumericUpDown();
        _chkAutoStart = new CheckBox();
        _chkShowArrow = new CheckBox();
        _chkRestoreOnExit = new CheckBox();
        _chkLeft = new CheckBox();
        _chkRight = new CheckBox();
        _chkTop = new CheckBox();
        _chkBottom = new CheckBox();
        _chkTopLeft = new CheckBox();
        _chkTopRight = new CheckBox();
        _chkBottomLeft = new CheckBox();
        _chkBottomRight = new CheckBox();
        _numAnimationDuration = new NumericUpDown();
        _numSnapBackCooldown = new NumericUpDown();
        _chkUseHide = new CheckBox();
        _lblUseHide = new Label();
        _languageCombo = new ComboBox();
        _lblSnapDistance = new Label();
        _lblCheckInterval = new Label();
        _lblPopupThreshold = new Label();
        _lblAnimationDuration = new Label();
        _lblSnapBackCooldown = new Label();
        _lblLanguage = new Label();
        _btnStart = new Button();
        _btnStop = new Button();
        _btnRecord = new Button();
        _btnRestore = new Button();
        _btnCancel = new Button();
        _btnOK = new Button();
        _btnApply = new Button();
        _statusLabel = new ToolStripStatusLabel();
        _tabControl = new TabControl();
        _tabGeneral = new TabPage();
        _tabEdges = new TabPage();
        _tabDisplay = new TabPage();
        _tabAbout = new TabPage();
        _arrowRenderer = new ScreenArrowRenderer();
        InitializeComponent();
        InitializeCustomComponents();
        LoadSettings();
        UpdateUILanguage();

        LocalizationService.Instance.OnLanguageChanged += OnLanguageChanged;
    }

    private void InitializeCustomComponents()
    {
        Size = new Size(520, 480);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = true;
        MaximizeBox = false;

        var mainPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(8)
        };
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // === TabControl ===
        _tabControl = new TabControl { Dock = DockStyle.Fill };

        // --- 常规标签页 ---
        _tabGeneral = new TabPage();
        BuildGeneralTab(_tabGeneral);
        _tabControl.TabPages.Add(_tabGeneral);

        // --- 边缘标签页 ---
        _tabEdges = new TabPage();
        BuildEdgesTab(_tabEdges);
        _tabControl.TabPages.Add(_tabEdges);

        // --- 显示参数标签页 ---
        _tabDisplay = new TabPage();
        BuildDisplayTab(_tabDisplay);
        _tabControl.TabPages.Add(_tabDisplay);

        // --- 关于标签页 ---
        _tabAbout = new TabPage();
        BuildAboutTab(_tabAbout);
        _tabControl.TabPages.Add(_tabAbout);

        mainPanel.Controls.Add(_tabControl, 0, 0);

        // === 按钮 ===
        var buttonPanel = new FlowLayoutPanel
            { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(2) };

        _btnCancel = new Button { Size = new Size(80, 30), DialogResult = DialogResult.Cancel };
        _btnCancel.Click += (_, _) => Close();

        _btnOK = new Button { Size = new Size(80, 30), DialogResult = DialogResult.OK };
        _btnOK.Click += BtnOK_Click;

        _btnApply = new Button { Size = new Size(80, 30) };
        _btnApply.Click += BtnApply_Click;

        _btnStart = new Button { Size = new Size(100, 30), Name = "btnStart" };
        _btnStart.Click += (_, _) => StartMonitoring();

        _btnStop = new Button { Size = new Size(100, 30), Enabled = false, Name = "btnStop" };
        _btnStop.Click += (_, _) => StopMonitoring();

        _btnRecord = new Button { Size = new Size(100, 30), Name = "btnRecord" };
        _btnRecord.Click += (_, _) => _snapService.RecordAllWindowLayouts();

        _btnRestore = new Button { Size = new Size(100, 30), Name = "btnRestore" };
        _btnRestore.Click += (_, _) => _snapService.RestoreSnappedWindows();

        buttonPanel.Controls.AddRange(new Control[]
            { _btnCancel, _btnOK, _btnApply, _btnRestore, _btnRecord, _btnStop, _btnStart });
        mainPanel.Controls.Add(buttonPanel, 0, 2);

        // === 状态栏 ===
        var statusStrip = new StatusStrip();
        _statusLabel = new ToolStripStatusLabel();
        statusStrip.Items.Add(_statusLabel);
        Controls.Add(statusStrip);

        Controls.Add(mainPanel);

        // 初始化系统托盘
        InitializeNotifyIcon();

        // 订阅事件
        _snapService.OnStatusChanged += msg =>
        {
            if (InvokeRequired) Invoke(() => _statusLabel.Text = msg);
            else _statusLabel.Text = msg;
        };

        _snapService.OnEdgeStateChanged += (info, edge, snapState) =>
        {
            if (InvokeRequired) Invoke(() => HandleEdgeStateChanged(info, edge, snapState));
            else HandleEdgeStateChanged(info, edge, snapState);
        };
    }

    // ====== 常规标签页 ======
    private void BuildGeneralTab(TabPage tab)
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(10) };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // 吸附距离
        _lblSnapDistance = new Label
            { AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(0, 4, 0, 0) };
        var snapDistPanel = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
        _numSnapDistance = new NumericUpDown { Minimum = 5, Maximum = 100, Value = 20, Width = 80 };
        snapDistPanel.Controls.Add(_numSnapDistance);
        snapDistPanel.Controls.Add(new Label { Text = "px", AutoSize = true, Padding = new Padding(4, 4, 0, 0) });

        // 检测间隔
        _lblCheckInterval = new Label
            { AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(0, 4, 0, 0) };
        var checkPanel = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
        _numCheckInterval = new NumericUpDown { Minimum = 10, Maximum = 1000, Value = 50, Width = 80 };
        checkPanel.Controls.Add(_numCheckInterval);
        checkPanel.Controls.Add(new Label { Text = "ms", AutoSize = true, Padding = new Padding(4, 4, 0, 0) });

        // 弹出阈值
        _lblPopupThreshold = new Label
            { AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(0, 4, 0, 0) };
        var popupPanel = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
        _numPopupThreshold = new NumericUpDown { Minimum = 5, Maximum = 50, Value = 15, Width = 80 };
        popupPanel.Controls.Add(_numPopupThreshold);
        popupPanel.Controls.Add(new Label { Text = "px", AutoSize = true, Padding = new Padding(4, 4, 0, 0) });

        panel.Controls.Add(_lblSnapDistance, 0, 0);
        panel.Controls.Add(snapDistPanel, 1, 0);
        panel.Controls.Add(_lblCheckInterval, 0, 1);
        panel.Controls.Add(checkPanel, 1, 1);
        panel.Controls.Add(_lblPopupThreshold, 0, 2);
        panel.Controls.Add(popupPanel, 1, 2);

        // 分隔线
        var sep = new Label { AutoSize = false, Height = 1, Dock = DockStyle.Top, BorderStyle = BorderStyle.Fixed3D };
        panel.Controls.Add(sep, 0, 3);
        panel.SetColumnSpan(sep, 2);

        // 功能开关
        _chkAutoStart = new CheckBox { AutoSize = true, Padding = new Padding(0, 4, 0, 0) };
        _chkShowArrow = new CheckBox { AutoSize = true, Padding = new Padding(0, 4, 0, 0) };
        _chkRestoreOnExit = new CheckBox { AutoSize = true, Padding = new Padding(0, 4, 0, 0) };

        panel.Controls.Add(_chkAutoStart, 0, 4);
        panel.SetColumnSpan(_chkAutoStart, 2);
        panel.Controls.Add(_chkShowArrow, 0, 5);
        panel.SetColumnSpan(_chkShowArrow, 2);
        panel.Controls.Add(_chkRestoreOnExit, 0, 6);
        panel.SetColumnSpan(_chkRestoreOnExit, 2);

        tab.Controls.Add(panel);
    }

    // ====== 显示参数标签页 ======
    private void BuildDisplayTab(TabPage tab)
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(10) };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // 动画时长
        _lblAnimationDuration = new Label
            { AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(0, 4, 0, 0) };
        var animPanel = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
        _numAnimationDuration = new NumericUpDown { Minimum = 50, Maximum = 2000, Value = 200, Width = 80 };
        animPanel.Controls.Add(_numAnimationDuration);
        animPanel.Controls.Add(new Label { Text = "ms", AutoSize = true, Padding = new Padding(4, 4, 0, 0) });

        // 缩回冷却
        _lblSnapBackCooldown = new Label
            { AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(0, 4, 0, 0) };
        var cooldownPanel = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
        _numSnapBackCooldown = new NumericUpDown { Minimum = 100, Maximum = 5000, Value = 500, Width = 80 };
        cooldownPanel.Controls.Add(_numSnapBackCooldown);
        cooldownPanel.Controls.Add(new Label { Text = "ms", AutoSize = true, Padding = new Padding(4, 4, 0, 0) });

        _lblUseHide = new Label
            { AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(0, 4, 0, 0) };
        _chkUseHide = new CheckBox { AutoSize = true, Checked = true, Padding = new Padding(0, 4, 0, 0) };

        panel.Controls.Add(_lblAnimationDuration, 0, 0);
        panel.Controls.Add(animPanel, 1, 0);
        panel.Controls.Add(_lblSnapBackCooldown, 0, 1);
        panel.Controls.Add(cooldownPanel, 1, 1);
        panel.Controls.Add(_lblUseHide, 0, 2);
        panel.Controls.Add(_chkUseHide, 1, 2);

        // 分隔线
        var sep = new Label { AutoSize = false, Height = 1, Dock = DockStyle.Top, BorderStyle = BorderStyle.Fixed3D };
        panel.Controls.Add(sep, 0, 3);
        panel.SetColumnSpan(sep, 2);

        // 语言选择（从基本设置移入）
        _lblLanguage = new Label
            { AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(0, 4, 0, 0) };
        var langPanel = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
        _languageCombo = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
        LoadLanguages();
        _languageCombo.SelectedIndexChanged += LanguageCombo_SelectedIndexChanged;
        langPanel.Controls.Add(_lblLanguage);
        langPanel.Controls.Add(_languageCombo);

        panel.Controls.Add(_lblLanguage, 0, 4);
        panel.Controls.Add(langPanel, 1, 4);

        tab.Controls.Add(panel);
    }

    // ====== 边缘标签页 ======
    private void BuildEdgesTab(TabPage tab)
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, Padding = new Padding(20) };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 33));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 34));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 33));

        _chkTopLeft = new CheckBox { AutoSize = true, Anchor = AnchorStyles.None, Checked = true };
        _chkTop = new CheckBox { AutoSize = true, Anchor = AnchorStyles.None, Checked = true };
        _chkTopRight = new CheckBox { AutoSize = true, Anchor = AnchorStyles.None, Checked = true };
        _chkLeft = new CheckBox { AutoSize = true, Anchor = AnchorStyles.None, Checked = true };
        _chkRight = new CheckBox { AutoSize = true, Anchor = AnchorStyles.None, Checked = true };
        _chkBottomLeft = new CheckBox { AutoSize = true, Anchor = AnchorStyles.None, Checked = true };
        _chkBottom = new CheckBox { AutoSize = true, Anchor = AnchorStyles.None, Checked = true };
        _chkBottomRight = new CheckBox { AutoSize = true, Anchor = AnchorStyles.None, Checked = true };

        // 3x3 网格布局（中心留空）
        panel.Controls.Add(_chkTopLeft, 0, 0);
        panel.Controls.Add(_chkTop, 1, 0);
        panel.Controls.Add(_chkTopRight, 2, 0);
        panel.Controls.Add(_chkLeft, 0, 1);
        // (1,1) 留空
        panel.Controls.Add(_chkRight, 2, 1);
        panel.Controls.Add(_chkBottomLeft, 0, 2);
        panel.Controls.Add(_chkBottom, 1, 2);
        panel.Controls.Add(_chkBottomRight, 2, 2);

        tab.Controls.Add(panel);
    }

    // ====== 关于标签页 ======
    private static void BuildAboutTab(TabPage tab)
    {
        var loc = LocalizationService.Instance;

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(20),
            WrapContents = false
        };

        var lblTitle = new Label
        {
            Text = loc.GetString("app_title"),
            Font = new Font(SystemFonts.DefaultFont.FontFamily, 14, FontStyle.Bold),
            AutoSize = true
        };

        var lblVersion = new Label
        {
            Text = loc.GetString("version", Program.Version),
            AutoSize = true
        };

        var lblAuthor = new Label
        {
            Text = loc.GetString("author", "Black_Moss"),
            AutoSize = true
        };

        var lblDesc = new Label
        {
            Text = loc.GetString("desc"),
            AutoSize = true,
            MaximumSize = new Size(400, 0)
        };

        panel.Controls.Add(lblTitle);
        panel.Controls.Add(new Label { Height = 10 }); // 间距
        panel.Controls.Add(lblVersion);
        panel.Controls.Add(lblAuthor);
        panel.Controls.Add(new Label { Height = 10 });
        panel.Controls.Add(lblDesc);

        tab.Controls.Add(panel);
    }

    // ====== 语言 ======
    private void LoadLanguages()
    {
        _languageCombo.Items.Clear();
        foreach (var culture in LocalizationService.Instance.GetSupportedCultures())
            _languageCombo.Items.Add(culture.DisplayName);

        var current = LocalizationService.Instance.CurrentCulture;
        for (var i = 0; i < _languageCombo.Items.Count; i++)
        {
            if (_languageCombo.Items[i]?.ToString() != GetDisplayName(current)) continue;
            _languageCombo.SelectedIndex = i;
            break;
        }
    }

    private static string GetDisplayName(string code) => code switch
    {
        "zh-CN" => "简体中文",
        "en-US" => "English",
        _ => code
    };

    private void LanguageCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        var cultures = LocalizationService.Instance.GetSupportedCultures();
        if (_languageCombo.SelectedIndex >= 0 && _languageCombo.SelectedIndex < cultures.Count)
            LocalizationService.Instance.SetLanguage(cultures[_languageCombo.SelectedIndex].Code);
    }

    private void OnLanguageChanged()
    {
        if (InvokeRequired) Invoke(UpdateUILanguage);
        else UpdateUILanguage();
    }

    private void UpdateUILanguage()
    {
        var loc = LocalizationService.Instance;

        Text = $"{loc.GetString("app_title")} - {loc.GetString("settings")}";

        // 标签页标题
        _tabGeneral.Text = loc.GetString("basic_settings");
        _tabEdges.Text = loc.GetString("enabled_edges");
        _tabDisplay.Text = loc.GetString("display_params");
        _tabAbout.Text = loc.GetString("about");

        // 基本设置标签
        _lblSnapDistance.Text = loc.GetString("snap_distance");
        _lblCheckInterval.Text = loc.GetString("check_interval");
        _lblPopupThreshold.Text = loc.GetString("popup_threshold");
        _chkAutoStart.Text = loc.GetString("auto_start");
        _chkShowArrow.Text = loc.GetString("show_arrow");
        _chkRestoreOnExit.Text = loc.GetString("restore_on_exit");

        // 边缘标签
        _chkLeft.Text = loc.GetString("edge_left");
        _chkRight.Text = loc.GetString("edge_right");
        _chkTop.Text = loc.GetString("edge_top");
        _chkBottom.Text = loc.GetString("edge_bottom");
        _chkTopLeft.Text = loc.GetString("edge_top_left");
        _chkTopRight.Text = loc.GetString("edge_top_right");
        _chkBottomLeft.Text = loc.GetString("edge_bottom_left");
        _chkBottomRight.Text = loc.GetString("edge_bottom_right");

        // 显示参数
        _lblAnimationDuration.Text = loc.GetString("animation_duration");
        _lblSnapBackCooldown.Text = loc.GetString("snap_back_cooldown");
        _lblUseHide.Text = loc.GetString("use_hide");

        // 语言
        _lblLanguage.Text = loc.GetString("language") + ':';

        // 按钮
        _btnStart.Text = loc.GetString("start_monitoring");
        _btnStop.Text = loc.GetString("stop_monitoring");
        _btnRecord.Text = loc.GetString("record_layout");
        _btnRestore.Text = loc.GetString("restore_layout");
        _btnCancel.Text = loc.GetString("cancel");
        _btnOK.Text = loc.GetString("ok");
        _btnApply.Text = loc.GetString("apply");

        // 托盘菜单
        _contextMenu.Items[0].Text = loc.GetString("show_settings");
        _contextMenu.Items[1].Text = loc.GetString("start_monitoring");
        _contextMenu.Items[2].Text = loc.GetString("stop_monitoring");
        _contextMenu.Items[4].Text = loc.GetString("exit");

        _notifyIcon.Text = loc.GetString("app_title");
        _statusLabel.Text = loc.GetString("ready");
    }

    private void InitializeNotifyIcon()
    {
        var loc = LocalizationService.Instance;

        _contextMenu = new ContextMenuStrip();
        _contextMenu.Items.Add(loc.GetString("show_settings"), null, (_, _) => ShowFromTray());
        _contextMenu.Items.Add(loc.GetString("start_monitoring"), null, (_, _) => StartMonitoring());
        _contextMenu.Items.Add(loc.GetString("stop_monitoring"), null, (_, _) => StopMonitoring());
        _contextMenu.Items.Add(new ToolStripSeparator());
        _contextMenu.Items.Add(loc.GetString("exit"), null, (_, _) => ExitApplication());

        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = loc.GetString("app_title"),
            Visible = true,
            ContextMenuStrip = _contextMenu
        };

        _notifyIcon.DoubleClick += (_, _) => ShowFromTray();
    }

    private void LoadSettings()
    {
        _settings = SettingsService.Load();

        _numSnapDistance.Value = _settings.SnapDistance;
        _numCheckInterval.Value = _settings.CheckInterval;
        _numPopupThreshold.Value = _settings.PopupThreshold;
        _numAnimationDuration.Value = _settings.AnimationDurationMs;
        _numSnapBackCooldown.Value = _settings.SnapBackCooldownMs;
        _chkUseHide.Checked = _settings.UseHide;
        _chkUseHide.Checked = _settings.UseHide;
        _chkAutoStart.Checked = _settings.AutoStart;
        _chkShowArrow.Checked = _settings.ShowArrow;
        _chkRestoreOnExit.Checked = _settings.RestoreOnExit;

        _chkLeft.Checked = _settings.EnabledEdges.Contains(EdgeType.Left);
        _chkRight.Checked = _settings.EnabledEdges.Contains(EdgeType.Right);
        _chkTop.Checked = _settings.EnabledEdges.Contains(EdgeType.Top);
        _chkBottom.Checked = _settings.EnabledEdges.Contains(EdgeType.Bottom);
        _chkTopLeft.Checked = _settings.EnabledEdges.Contains(EdgeType.TopLeft);
        _chkTopRight.Checked = _settings.EnabledEdges.Contains(EdgeType.TopRight);
        _chkBottomLeft.Checked = _settings.EnabledEdges.Contains(EdgeType.BottomLeft);
        _chkBottomRight.Checked = _settings.EnabledEdges.Contains(EdgeType.BottomRight);
    }

    private void SaveSettings()
    {
        _settings.SnapDistance = (int)_numSnapDistance.Value;
        _settings.CheckInterval = (int)_numCheckInterval.Value;
        _settings.PopupThreshold = (int)_numPopupThreshold.Value;
        _settings.AnimationDurationMs = (int)_numAnimationDuration.Value;
        _settings.SnapBackCooldownMs = (int)_numSnapBackCooldown.Value;
        _settings.UseHide = _chkUseHide.Checked;
        _settings.UseHide = _chkUseHide.Checked;
        _settings.AutoStart = _chkAutoStart.Checked;
        _settings.ShowArrow = _chkShowArrow.Checked;
        _settings.RestoreOnExit = _chkRestoreOnExit.Checked;

        _settings.EnabledEdges.Clear();
        if (_chkLeft.Checked) _settings.EnabledEdges.Add(EdgeType.Left);
        if (_chkRight.Checked) _settings.EnabledEdges.Add(EdgeType.Right);
        if (_chkTop.Checked) _settings.EnabledEdges.Add(EdgeType.Top);
        if (_chkBottom.Checked) _settings.EnabledEdges.Add(EdgeType.Bottom);
        if (_chkTopLeft.Checked) _settings.EnabledEdges.Add(EdgeType.TopLeft);
        if (_chkTopRight.Checked) _settings.EnabledEdges.Add(EdgeType.TopRight);
        if (_chkBottomLeft.Checked) _settings.EnabledEdges.Add(EdgeType.BottomLeft);
        if (_chkBottomRight.Checked) _settings.EnabledEdges.Add(EdgeType.BottomRight);

        _snapService.UpdateSettings(_settings);
        SettingsService.Save(_settings);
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

    private void StartMonitoring()
    {
        _snapService.Start();
        _statusLabel.Text = LocalizationService.Instance.GetString("monitoring_started");
        _btnStart.Enabled = false;
        _btnStop.Enabled = true;
    }

    private void StopMonitoring()
    {
        _snapService.Stop();
        _statusLabel.Text = LocalizationService.Instance.GetString("monitoring_stopped");
        _btnStart.Enabled = true;
        _btnStop.Enabled = false;
    }

    private void HandleEdgeStateChanged(WindowInfo info, EdgeType edge, WindowSnapState snapState)
    {
        if (snapState == WindowSnapState.NearEdge && edge != EdgeType.None && _settings.ShowArrow)
            _arrowRenderer.Show(info, edge);
        else
            _arrowRenderer.Hide();
    }

    private void ShowFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        _snapService.RestoreSnappedWindows();
        _snapService.Stop();
        _arrowRenderer.Dispose();
        _notifyIcon.Dispose();
        Application.Exit();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized) Hide();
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
            _arrowRenderer.Dispose();
        }

        base.Dispose(disposing);
    }
}
